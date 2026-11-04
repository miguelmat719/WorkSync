using WorkSync.App.Models;
using WorkSync.Contracts;

namespace WorkSync.App.Services;

public class SyncService
{
    private readonly WorkOrderDatabase _database;
    private readonly HttpClient _http;
    private const string LastPullKey = "LastPullUtc";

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