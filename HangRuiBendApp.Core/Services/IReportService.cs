using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 报表服务：把报警与历史数据导出为可由 Excel 打开的 CSV 报表。
/// </summary>
public interface IReportService
{
    /// <summary>报表输出目录。</summary>
    string ReportDirectory { get; }

    /// <summary>导出报警报表。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="level">报警级别筛选；为 null 表示全部。</param>
    /// <returns>导出结果。</returns>
    ReportExportResult ExportAlarmReport(DateTime from, DateTime to, AlarmLevel? level = null);

    /// <summary>导出历史数据报表。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <returns>导出结果。</returns>
    ReportExportResult ExportHistoryReport(DateTime from, DateTime to);

    /// <summary>导出当前工序阶段耗时报表。</summary>
    /// <param name="records">阶段停留记录。</param>
    /// <returns>导出结果。</returns>
    ReportExportResult ExportProductionStageReport(IReadOnlyList<ProductionStageRecord> records);

    /// <summary>清理过期报表文件。</summary>
    /// <param name="keepDays">保留天数。</param>
    /// <returns>删除的文件数量。</returns>
    int CleanOldReports(int keepDays);
}
