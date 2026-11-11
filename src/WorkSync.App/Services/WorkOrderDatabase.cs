using System.Text.Json;
using WorkSync.App.Models;
using SQLite;
using WorkSync.Contracts;

namespace WorkSync.App.Services;

public class WorkOrderDatabase
{
    private SQLiteAsyncConnection? _db;

    public static string DbPath =>
        Path.Combine(FileSystem.AppDataDirectory, "worksync.db3");

    private async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_db is not null)
            return _db;

        _db = new SQLiteAsyncConnection(DbPath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
        await _db.CreateTableAsync<WorkOrder>();
        await _db.CreateTableAsync<AuditEntry>();
        return _db;
    }

    public async Task<List<WorkOrder>> GetActiveAsync()
    {
        var db = await GetConnectionAsync();
        return await db.Table<WorkOrder>()
            .Where(w => w.IsDeleted == false)
            .OrderByDescending(w => w.LastModifiedUtc)
            .ToListAsync();
    }

    public Task CreateAsync(WorkOrder order) => SaveAsync(order);

    public Task UpdateAsync(WorkOrder order) => SaveAsync(order);

    public Task DeleteAsync(WorkOrder order)
    {
        order.IsDeleted = true;
        return SaveAsync(order);
    }
    public async Task<int> GetPendingCountAsync()
    {
        var db = await GetConnectionAsync();
        return await db.Table<WorkOrder>()
    .CountAsync(w => w.IsNew || w.IsDirty);
    }

    public async Task<List<WorkOrder>> GetPendingAsync()
    {
        var db = await GetConnectionAsync();
        return await db.Table<WorkOrder>()
            .Where(w => w.IsNew || w.IsDirty)
            .ToListAsync();
    }

    public async Task MarkSyncedAsync(IEnumerable<string> ids)
    {
        var db = await GetConnectionAsync();
        foreach (var id in ids)
        {
            var order = await db.FindAsync<WorkOrder>(id);
            if (order is null)
                continue;

            order.IsNew = false;
            order.IsDirty = false;
            await db.UpdateAsync(order);
        }
    }
    public async Task<List<AuditEntry>> GetAuditAfterAsync(int lastId)
    {
        var db = await GetConnectionAsync();
        return await db.Table<AuditEntry>()
            .Where(a => a.Id > lastId)
            .OrderBy(a => a.Id)
            .ToListAsync();
    }

    public async Task LogConflictAsync(string workOrderId, string result)
    {
        var db = await GetConnectionAsync();
        await db.InsertAsync(new AuditEntry
        {
            WorkOrderId = workOrderId,
            Action = "Conflict",
            ChangedBy = AppSettings.DeviceId,
            TimestampUtc = DateTime.UtcNow,
            Source = "Local",
            ChangesJson = JsonSerializer.Serialize(new { Result = result })
        });
    }
    public async Task<int> ApplyIncomingAsync(IEnumerable<WorkOrderDto> changes)
    {
        var db = await GetConnectionAsync();
        var applied = 0;

        foreach (var dto in changes)
        {
            var incomingTime = dto.LastModifiedUtc.ToUniversalTime();

            await db.RunInTransactionAsync(conn =>
            {
                var local = conn.Find<WorkOrder>(dto.Id);

                // Keep a local edit that is still pending and newer than the server copy.
                if (local is not null && (local.IsNew || local.IsDirty) &&
                    DateTime.SpecifyKind(local.LastModifiedUtc, DateTimeKind.Utc) > incomingTime)
                    return;

                var before = local is null ? null : conn.Find<WorkOrder>(dto.Id);

                local ??= new WorkOrder { Id = dto.Id };
                local.Title = dto.Title;
                local.Description = dto.Description;
                local.Status = dto.Status;
                local.AssignedTo = dto.AssignedTo;
                local.LastModifiedUtc = incomingTime;
                local.ModifiedBy = dto.ModifiedBy;
                local.IsDeleted = dto.IsDeleted;
                local.IsNew = false;
                local.IsDirty = false;

                conn.InsertOrReplace(local);
                WriteAudit(conn, before, local, dto.ModifiedBy, incomingTime, "Pull");
                applied++;
            });
        }

        return applied;
    }

    private async Task SaveAsync(WorkOrder order)
    {
        var db = await GetConnectionAsync();
        order.LastModifiedUtc = DateTime.UtcNow;
        order.ModifiedBy = AppSettings.DeviceId;
        order.IsDirty = true;

        await db.RunInTransactionAsync(conn =>
        {
            var before = conn.Find<WorkOrder>(order.Id);
            conn.InsertOrReplace(order);
            WriteAudit(conn, before, order, order.ModifiedBy, order.LastModifiedUtc, "Local");
        });
    }

    private static void WriteAudit(SQLiteConnection conn, WorkOrder? before, WorkOrder after,
        string changedBy, DateTime timestampUtc, string source)
    {
        var changes = new Dictionary<string, FieldChange>();
        AddChange(changes, nameof(WorkOrder.Title), before?.Title, after.Title);
        AddChange(changes, nameof(WorkOrder.Description), before?.Description, after.Description);
        AddChange(changes, nameof(WorkOrder.Status), before?.Status, after.Status);
        AddChange(changes, nameof(WorkOrder.AssignedTo), before?.AssignedTo, after.AssignedTo);

        string action;
        if (before is null)
            action = after.IsDeleted ? "Delete" : "Create";
        else if (after.IsDeleted && !before.IsDeleted)
            action = "Delete";
        else if (changes.Count == 0)
            return; // Nothing changed, e.g. the server echoing back this device's own push.
        else
            action = "Update";

        conn.Insert(new AuditEntry
        {
            WorkOrderId = after.Id,
            Action = action,
            ChangedBy = changedBy,
            TimestampUtc = timestampUtc,
            Source = source,
            ChangesJson = JsonSerializer.Serialize(changes)
        });
    }

    private static void AddChange(Dictionary<string, FieldChange> changes, string field,
        string? before, string after)
    {
        if (before == after || (before is null && string.IsNullOrEmpty(after)))
            return;

        changes[field] = new FieldChange(before, after);
    }

    private record FieldChange(string? Before, string After);
}