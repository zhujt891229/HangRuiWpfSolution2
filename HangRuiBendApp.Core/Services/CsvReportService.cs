using System.Text;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// CSV 报表服务实现：按时间范围从报警服务与历史服务读取数据，生成带 BOM 的 UTF-8 CSV 文件。
/// </summary>
public sealed class CsvReportService : IReportService
{
    /// <summary>报警服务。</summary>
    private readonly IAlarmService _alarmService;

    /// <summary>历史数据服务。</summary>
    private readonly IHistoryService _historyService;

    /// <summary>
    /// 创建报表服务。
    /// </summary>
    /// <param name="alarmService">报警服务。</param>
    /// <param name="historyService">历史数据服务。</param>
    /// <param name="reportDirectory">报表输出目录，可为空。</param>
    public CsvReportService(
        IAlarmService alarmService,
        IHistoryService historyService,
        string? reportDirectory = null)
    {
        _alarmService = alarmService;
        _historyService = historyService;
        ReportDirectory = reportDirectory ?? Path.Combine(AppContext.BaseDirectory, "reports");
        Directory.CreateDirectory(ReportDirectory);
    }

    /// <summary>报表输出目录。</summary>
    public string ReportDirectory { get; }

    /// <summary>导出报警报表。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="level">报警级别筛选。</param>
    /// <returns>导出结果。</returns>
    public ReportExportResult ExportAlarmReport(DateTime from, DateTime to, AlarmLevel? level = null)
    {
        var alarms = _alarmService.Query(from, to, level, null);
        var lines = new List<string>
        {
            "Occurred At,Code,Level,Alarm Message,Area,Source,Is Active,Cleared At,Acknowledged At,Acknowledged By"
        };

        lines.AddRange(alarms.Select(alarm => Join(
            alarm.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"),
            alarm.Code,
            alarm.Level.ToString(),
            alarm.Message,
            alarm.Area,
            alarm.Source,
            alarm.IsActive ? "Yes" : "No",
            alarm.ClearedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
            alarm.AcknowledgedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
            alarm.AcknowledgedBy)));

        var path = WriteReport("alarm-report", lines);
        return new ReportExportResult
        {
            FilePath = path,
            RowCount = alarms.Count,
            Summary = $"Alarm report generated: {alarms.Count} records."
        };
    }

    /// <summary>导出历史数据报表。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <returns>导出结果。</returns>
    public ReportExportResult ExportHistoryReport(DateTime from, DateTime to)
    {
        var points = _historyService.QueryAll(from, to, 10000);
        var lines = new List<string>
        {
            "Sample Time,Point Name,Group,Value,Unit"
        };

        lines.AddRange(points.Select(point => Join(
            point.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            point.TagName,
            point.Group,
            point.Value.ToString("F4"),
            point.Unit)));

        var path = WriteReport("history-report", lines);
        return new ReportExportResult
        {
            FilePath = path,
            RowCount = points.Count,
            Summary = $"History data report generated: {points.Count} sample records."
        };
    }

    /// <summary>导出当前工序阶段耗时报表。</summary>
    /// <param name="records">阶段停留记录。</param>
    /// <returns>导出结果。</returns>
    public ReportExportResult ExportProductionStageReport(IReadOnlyList<ProductionStageRecord> records)
    {
        var stageRecords = records ?? Array.Empty<ProductionStageRecord>();
        var lines = new List<string>
        {
            "No.,Stage,Start Time,End Time,Duration (s),Completed"
        };

        for (var index = 0; index < stageRecords.Count; index++)
        {
            var record = stageRecords[index];
            lines.Add(Join(
                (index + 1).ToString(),
                record.StageName,
                record.StartedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                record.EndedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
                record.Duration.TotalSeconds.ToString("F3"),
                record.EndedAt is null ? "No" : "Yes"));
        }

        var path = WriteReport("production-stage-report", lines);
        return new ReportExportResult
        {
            FilePath = path,
            RowCount = stageRecords.Count,
            Summary = $"Stage duration report generated: {stageRecords.Count} records."
        };
    }

    /// <inheritdoc />
    public int CleanOldReports(int keepDays)
    {
        var threshold = DateTime.Now.AddDays(-Math.Max(0, keepDays));
        var deleted = 0;

        foreach (var file in Directory.GetFiles(ReportDirectory, "*.csv"))
        {
            try
            {
                if (File.GetLastWriteTime(file) >= threshold)
                {
                    continue;
                }

                File.Delete(file);
                deleted++;
            }
            catch (IOException)
            {
                // 文件被占用时跳过，后续清理可重试。
            }
        }

        return deleted;
    }

    /// <summary>写入报表文件并返回文件路径。</summary>
    /// <param name="prefix">文件名前缀。</param>
    /// <param name="lines">CSV 行集合。</param>
    /// <returns>生成的文件路径。</returns>
    private string WriteReport(string prefix, IReadOnlyList<string> lines)
    {
        var path = Path.Combine(ReportDirectory, $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        File.WriteAllLines(path, lines, new UTF8Encoding(true));
        return path;
    }

    /// <summary>把一行字段拼接为 CSV 文本，自动转义引号与逗号。</summary>
    /// <param name="fields">字段值集合。</param>
    /// <returns>CSV 行文本。</returns>
    private static string Join(params string?[] fields)
    {
        return string.Join(",", fields.Select(field =>
        {
            var value = field ?? string.Empty;
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }));
    }
}
