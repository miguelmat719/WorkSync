using SQLite;

namespace WorkSync.App.Models;

public class WorkOrder
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public string AssignedTo { get; set; } = string.Empty;
    public DateTime LastModifiedUtc { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public bool IsNew { get; set; } = true;
    public bool IsDirty { get; set; } = true;

    // Display only, not stored in SQLite.
    [Ignore]
    public string Reference => $"WO-{Id[..Math.Min(6, Id.Length)].ToUpperInvariant()}";

    [Ignore]
    public string AssigneeDisplay => string.IsNullOrWhiteSpace(AssignedTo) ? "Unassigned" : AssignedTo;
}