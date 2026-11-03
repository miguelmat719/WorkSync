namespace WorkSync.Contracts;

public record PullResult(List<WorkOrderDto> Changes, DateTime ServerTime);
