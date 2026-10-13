namespace WorkSync.Api.Data;

public class WorkOrderEntity
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public string AssignedTo { get; set; } = string.Empty;
    public DateTime LastModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public DateTime ServerUpdatedUtc { get; set; }
}