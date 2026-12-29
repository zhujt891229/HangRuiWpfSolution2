using SqlSugar;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 操作日志数据库实体。
/// </summary>
[SugarTable("OperationLogs")]
public sealed class OperationLogEntity
{
    /// <summary>日志标识，自增主键。</summary>
    [SugarColumn(ColumnDataType = "INTEGER", IsPrimaryKey = true, IsIdentity = true)]
    public long Id { get; set; }

    /// <summary>日志时间。</summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>日志级别。</summary>
    [SugarColumn(Length = 50)]
    public string Level { get; set; } = "Info";

    /// <summary>操作者。</summary>
    [SugarColumn(Length = 100)]
    public string User { get; set; } = "System";

    /// <summary>日志分类。</summary>
    [SugarColumn(Length = 100)]
    public string Category { get; set; } = string.Empty;

    /// <summary>日志正文。</summary>
    [SugarColumn(ColumnDataType = "TEXT")]
    public string Message { get; set; } = string.Empty;
}
