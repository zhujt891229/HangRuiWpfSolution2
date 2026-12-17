namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 报表导出结果：记录生成文件路径、数据行数与摘要。
/// </summary>
public sealed class ReportExportResult
{
    /// <summary>生成的报表文件完整路径。</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>导出的数据行数。</summary>
    public int RowCount { get; set; }

    /// <summary>导出摘要文字。</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>生成时间。</summary>
    public DateTime GeneratedAt { get; set; } = DateTime.Now;
}
