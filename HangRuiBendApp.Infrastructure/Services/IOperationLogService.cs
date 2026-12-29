using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 操作日志服务：记录并展示操作历史。
/// </summary>
public interface IOperationLogService
{
    /// <summary>当前的日志条目集合（最新在前）。</summary>
    IReadOnlyList<OperationLogEntry> Entries { get; }

    /// <summary>日志集合发生变化时触发的事件。</summary>
    event EventHandler? Changed;

    /// <summary>
    /// 记录一条日志。
    /// </summary>
    /// <param name="category">日志分类。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="level">日志级别，默认“Info”。</param>
    /// <param name="user">操作者名称；为空时自动取当前登录用户。</param>
    void Log(string category, string message, string level = "Info", string? user = null);

    /// <summary>清空内存中的日志条目。</summary>
    void Clear();
}
