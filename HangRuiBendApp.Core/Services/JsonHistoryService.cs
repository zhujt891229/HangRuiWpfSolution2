using System.Text.Json;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 基于按天分片 JSON 文件的历史数据服务。
/// </summary>
public sealed class JsonHistoryService : IHistoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _directory;
    private readonly object _sync = new();

    /// <summary>
    /// 创建历史数据服务。
    /// </summary>
    /// <param name="directory">历史文件目录。</param>
    public JsonHistoryService(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    /// <summary>记录一批采样点。</summary>
    /// <param name="points">采样点集合。</param>
    public void Append(IEnumerable<HistoryDataPoint> points)
    {
        var grouped = points.GroupBy(point => point.Timestamp.Date);
        foreach (var group in grouped)
        {
            AppendForDate(group.Key, group.ToList());
        }
    }

    /// <summary>查询指定点位的历史值。</summary>
    /// <param name="tagName">点位名称。</param>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="maxPoints">最大返回点数。</param>
    /// <returns>历史采样点。</returns>
    public IReadOnlyList<HistoryDataPoint> Query(string tagName, DateTime from, DateTime to, int maxPoints = 2000)
    {
        var result = new List<HistoryDataPoint>();
        var date = from.Date;

        lock (_sync)
        {
            while (date <= to.Date)
            {
                var path = GetPath(date);
                if (File.Exists(path))
                {
                    try
                    {
                        var points = JsonSerializer.Deserialize<List<HistoryDataPoint>>(File.ReadAllText(path), JsonOptions);
                        if (points is not null)
                        {
                            result.AddRange(points.Where(point =>
                                string.Equals(point.TagName, tagName, StringComparison.OrdinalIgnoreCase)
                                && point.Timestamp >= from
                                && point.Timestamp <= to));
                        }
                    }
                    catch (JsonException)
                    {
                        // 损坏的历史分片跳过。
                    }
                }

                date = date.AddDays(1);
            }
        }

        return result.OrderBy(point => point.Timestamp).Take(maxPoints).ToList();
    }

    /// <summary>查询时间范围内全部点位的历史值。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="maxPoints">最大返回点数。</param>
    /// <returns>按时间升序排列的历史采样点。</returns>
    public IReadOnlyList<HistoryDataPoint> QueryAll(DateTime from, DateTime to, int maxPoints = 5000)
    {
        var result = new List<HistoryDataPoint>();
        var date = from.Date;

        lock (_sync)
        {
            while (date <= to.Date)
            {
                var path = GetPath(date);
                if (File.Exists(path))
                {
                    try
                    {
                        var points = JsonSerializer.Deserialize<List<HistoryDataPoint>>(File.ReadAllText(path), JsonOptions);
                        if (points is not null)
                        {
                            result.AddRange(points.Where(point => point.Timestamp >= from && point.Timestamp <= to));
                        }
                    }
                    catch (JsonException)
                    {
                        // 损坏的历史分片跳过。
                    }
                }

                date = date.AddDays(1);
            }
        }

        return result.OrderBy(point => point.Timestamp).Take(maxPoints).ToList();
    }

    /// <summary>清理指定日期之前的历史文件。</summary>
    /// <param name="before">保留边界。</param>
    public void PurgeBefore(DateTime before)
    {
        lock (_sync)
        {
            foreach (var file in Directory.GetFiles(_directory, "history-*.json"))
            {
                if (File.GetLastWriteTime(file) < before)
                {
                    File.Delete(file);
                }
            }
        }
    }

    private void AppendForDate(DateTime date, IReadOnlyList<HistoryDataPoint> points)
    {
        var path = GetPath(date);

        lock (_sync)
        {
            var existing = new List<HistoryDataPoint>();
            if (File.Exists(path))
            {
                try
                {
                    existing = JsonSerializer.Deserialize<List<HistoryDataPoint>>(File.ReadAllText(path), JsonOptions)
                               ?? new List<HistoryDataPoint>();
                }
                catch (JsonException)
                {
                    existing = new List<HistoryDataPoint>();
                }
            }

            existing.AddRange(points);
            File.WriteAllText(path, JsonSerializer.Serialize(existing, JsonOptions));
        }
    }

    private string GetPath(DateTime date)
    {
        return Path.Combine(_directory, $"history-{date:yyyyMMdd}.json");
    }
}
