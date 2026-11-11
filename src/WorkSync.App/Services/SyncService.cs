using WorkSync.App.Models;
using WorkSync.Contracts;

namespace WorkSync.App.Services;

public class SyncService
{
    private readonly WorkOrderDatabase _database;
    private readonly HttpClient _http;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private const string LastPullKey = "LastPullUtc";
    private const string LastAuditIdKey = "LastAuditId";

    public SyncService(WorkOrderDatabase database)
    {
        _database = database;
        _http = new HttpClient
        {
            BaseAddress = new Uri(AppSettings.ApiBaseUrl),
            Timeout = TimeSpan.FromSeconds(15)
        };
        _http.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
    }

    public async Task<string> PushAsync()
    {
        var pending = await _database.GetPendingAsync();
        if (pending.Count == 0)
            return "Nothing to push";

        var payload = pending.Select(ToDto).ToList();

        try
        {
            var response = await _http.PostAsJsonAsync("/pushChanges", payload);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<PushResult>();
            if (result is null)
                return "Push failed: empty response, changes kept";

            await _database.MarkSyncedAsync(result.Applied);
            foreach (var id in result.Rejected)
                await _database.LogConflictAsync(id, "Push rejected: server copy captured later on another device");
            return $"Pushed {result.Applied.Count}, rejected {result.Rejected.Count}";
        }
        catch (Exception ex)
        {
            return $"Push failed, changes kept: {ex.Message}";
        }
    }
    public async Task<string> PullAsync()
    {
        var since = Preferences.Default.Get(LastPullKey, DateTime.MinValue);
        var url = since == DateTime.MinValue
            ? "/changes"
            : $"/changes?since={Uri.EscapeDataString(since.ToString("o"))}";

        try
        {
            var result = await _http.GetFromJsonAsync<PullResult>(url);
            if (result is null)
                return "Pull failed: empty response, will retry";

            var applied = await _database.ApplyIncomingAsync(result.Changes);
            Preferences.Default.Set(LastPullKey,
                DateTime.SpecifyKind(result.ServerTime, DateTimeKind.Utc));

            return $"Pulled {result.Changes.Count}, applied {applied}";
        }
        catch (Exception ex)
        {
            return $"Pull failed, will retry: {ex.Message}";
        }
    }

    public async Task<string> PushAuditAsync()
    {
        var lastId = Preferences.Default.Get(LastAuditIdKey, 0);
        var entries = await _database.GetAuditAfterAsync(lastId);
        if (entries.Count == 0)
            return "Audit up to date";

        // Pulled entries already exist on the server from the device that made them.
        var payload = entries
            .Where(a => a.Source == "Local")
            .Select(a => new AuditEntryDto
            {
                DeviceEntryId = a.Id,
                WorkOrderId = a.WorkOrderId,
                Action = a.Action,
                ChangedBy = a.ChangedBy,
                TimestampUtc = DateTime.SpecifyKind(a.TimestampUtc, DateTimeKind.Utc),
                Source = a.Source,
                ChangesJson = a.ChangesJson
            })
            .ToList();

        try
        {
            if (payload.Count > 0)
            {
                var response = await _http.PostAsJsonAsync("/pushAudit", payload);
                response.EnsureSuccessStatusCode();
            }

            Preferences.Default.Set(LastAuditIdKey, entries.Max(a => a.Id));
            return $"Audit sent {payload.Count}";
        }
        catch (Exception ex)
        {
            return $"Audit push failed, will retry: {ex.Message}";
        }
    }

    public async Task<string> SyncAllAsync()
    {
        if (!await _gate.WaitAsync(0))
            return "Sync already running";

        try
        {
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                var waiting = await _database.GetPendingCountAsync();
                return $"Offline, sync skipped. {waiting} changes waiting";
            }

            var push = await PushAsync();
            var audit = await PushAuditAsync();
            var pull = await PullAsync();
            return $"{push}. {audit}. {pull}";
        }
        finally
        {
            _gate.Release();
        }
    }

    private static WorkOrderDto ToDto(WorkOrder w) => new()
    {
        Id = w.Id,
        Title = w.Title,
        Description = w.Description,
        Status = w.Status,
        AssignedTo = w.AssignedTo,
        LastModifiedUtc = DateTime.SpecifyKind(w.LastModifiedUtc, DateTimeKind.Utc),
        ModifiedBy = w.ModifiedBy,
        IsDeleted = w.IsDeleted,
        Operation = w.IsDeleted ? "Delete" : w.IsNew ? "Create" : "Update"
    };
}