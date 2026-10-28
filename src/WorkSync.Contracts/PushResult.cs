namespace WorkSync.Contracts;

public record PushResult(List<string> Applied, List<string> Rejected, DateTime ServerTime);
