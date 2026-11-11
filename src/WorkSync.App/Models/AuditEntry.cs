using SQLite;

namespace WorkSync.App.Models;

public class AuditEntry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string WorkOrderId { get; set; } = string.Empty;

    // Create, Update, or Delete
    public string Action { get; set; } = string.Empty;

    public string ChangedBy { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }

    // Local (made on this device) or Pull (received during sync)
    public string Source { get; set; } = string.Empty;

    // Changed fields as { "Field": { "Before": ..., "After": ... } }
    public string ChangesJson { get; set; } = "{}";
}
