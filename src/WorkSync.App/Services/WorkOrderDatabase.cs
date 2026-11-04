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
    public async Task<int> ApplyIncomingAsync(IEnumerable<WorkOrderDto> changes)
    {
        var db = await GetConnectionAsync();
        var applied = 0;

        foreach (var dto in changes)
        {
            var local = await db.FindAsync<WorkOrder>(dto.Id);
            var incomingTime = dto.LastModifiedUtc.ToUniversalTime();

            // Keep a local edit that is still pending and newer than the server copy.
            if (local is not null && (local.IsNew || local.IsDirty) &&
                DateTime.SpecifyKind(local.LastModifiedUtc, DateTimeKind.Utc) > incomingTime)
                continue;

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

            await db.InsertOrReplaceAsync(local);
            applied++;
        }

        return applied;
    }

    private async Task SaveAsync(WorkOrder order)
    {
        var db = await GetConnectionAsync();
        order.LastModifiedUtc = DateTime.UtcNow;
        order.ModifiedBy = AppSettings.DeviceId;
        order.IsDirty = true;
        await db.InsertOrReplaceAsync(order);
    }
}