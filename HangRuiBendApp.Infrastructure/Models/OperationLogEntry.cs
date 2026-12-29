namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 操作日志条目：记录一次操作或系统事件，便于追溯操作历史。
/// </summary>
public sealed class OperationLogEntry
{
    /// <summary>日志产生时间。</summary>
    public DateTime Timestamp { get; init; } = DateTime.Now;

    /// <summary>日志级别，例如“Info”“Warning”。</summary>
    public string Level { get; init; } = "Info";

    /// <summary>操作者名称，未登录时为“系统”。</summary>
    public string User { get; init; } = "System";

    /// <summary>日志分类，例如“配方”“通信”。</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>日志正文。</summary>
    public string Message { get; init; } = string.Empty;
}
