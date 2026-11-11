namespace WorkSync.Contracts;

public class AuditEntryDto
{
    public int DeviceEntryId { get; set; }
    public string WorkOrderId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public string Source { get; set; } = string.Empty;
    public string ChangesJson { get; set; } = "{}";
}