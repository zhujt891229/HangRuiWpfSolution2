namespace HangRuiBendApp.Infrastructure.Models;

public sealed class OperationLogEntry
{
    public DateTime Timestamp { get; init; } = DateTime.Now;

    public string Level { get; init; } = "信息";

    public string User { get; init; } = "系统";

    public string Category { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}
