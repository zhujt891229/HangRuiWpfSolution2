using SqlSugar;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 数据库结构版本记录。
/// </summary>
[SugarTable("SchemaVersion")]
public sealed class SchemaVersionEntity
{
    /// <summary>固定记录标识。</summary>
    [SugarColumn(IsPrimaryKey = true)]
    public int Id { get; set; } = 1;

    /// <summary>当前结构版本。</summary>
    public int Version { get; set; }

    /// <summary>最近一次升级说明。</summary>
    [SugarColumn(Length = 200)]
    public string Description { get; set; } = string.Empty;

    /// <summary>升级时间。</summary>
    public DateTime AppliedAt { get; set; } = DateTime.Now;
}
