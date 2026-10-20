using WorkSync.App.Models;
using SQLite;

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

    // Placeholder. Change tracking replaces this with a real count.
    public Task<int> GetPendingCountAsync() => Task.FromResult(0);

    private async Task SaveAsync(WorkOrder order)
    {
        var db = await GetConnectionAsync();
        order.LastModifiedUtc = DateTime.UtcNow;
        order.ModifiedBy = AppSettings.DeviceId;
        await db.InsertOrReplaceAsync(order);
    }
}