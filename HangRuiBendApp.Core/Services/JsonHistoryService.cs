using System.Text;
using System.Text.Json;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 基于按天分片 JSONL 文件的历史数据服务。
/// 新数据以追加方式写入 history-yyyyMMdd.jsonl；旧 history-yyyyMMdd.json 仍兼容读取。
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
        return ReadRange(from, to, maxPoints)
            .Where(point => string.Equals(point.TagName, tagName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>查询时间范围内全部点位的历史值。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="maxPoints">最大返回点数。</param>
    /// <returns>按时间升序排列的历史采样点。</returns>
    public IReadOnlyList<HistoryDataPoint> QueryAll(DateTime from, DateTime to, int maxPoints = 5000)
    {
        return ReadRange(from, to, maxPoints);
    }

    /// <summary>清理指定日期之前的历史文件。</summary>
    /// <param name="before">保留边界。</param>
    public void PurgeBefore(DateTime before)
    {
        lock (_sync)
        {
            foreach (var file in Directory.GetFiles(_directory, "history-*.json*"))
            {
                if (File.GetLastWriteTime(file) < before)
                {
                    File.Delete(file);
                }
            }
        }
    }

    private IReadOnlyList<HistoryDataPoint> ReadRange(DateTime from, DateTime to, int maxPoints)
    {
        var result = new List<HistoryDataPoint>();
        var date = from.Date;

        lock (_sync)
        {
            while (date <= to.Date)
            {
                result.AddRange(ReadForDate(date)
                    .Where(point => point.Timestamp >= from && point.Timestamp <= to));
                date = date.AddDays(1);
            }
        }

        return result
            .OrderBy(point => point.Timestamp)
            .Take(Math.Max(0, maxPoints))
            .ToList();
    }

    private IEnumerable<HistoryDataPoint> ReadForDate(DateTime date)
    {
        var jsonlPath = GetJsonlPath(date);
        if (File.Exists(jsonlPath))
        {
            foreach (var line in File.ReadLines(jsonlPath))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                HistoryDataPoint? point;
                try
                {
                    point = JsonSerializer.Deserialize<HistoryDataPoint>(line, JsonOptions);
                }
                catch (JsonException)
                {
                    continue;
                }

                if (point is not null)
                {
                    yield return point;
                }
            }
        }

        var legacyPath = GetLegacyPath(date);
        if (File.Exists(legacyPath))
        {
            List<HistoryDataPoint>? legacy;
            try
            {
                legacy = JsonSerializer.Deserialize<List<HistoryDataPoint>>(
                    File.ReadAllText(legacyPath),
                    JsonOptions);
            }
            catch (JsonException)
            {
                legacy = null;
            }

            if (legacy is not null)
            {
                foreach (var point in legacy)
                {
                    yield return point;
                }
            }
        }
    }

    private void AppendForDate(DateTime date, IReadOnlyList<HistoryDataPoint> points)
    {
        if (points.Count == 0)
        {
            return;
        }

        lock (_sync)
        {
            var path = GetJsonlPath(date);
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            foreach (var point in points)
            {
                writer.WriteLine(JsonSerializer.Serialize(point, JsonOptions));
            }
        }
    }

    private string GetJsonlPath(DateTime date)
    {
        return Path.Combine(_directory, $"history-{date:yyyyMMdd}.jsonl");
    }

    private string GetLegacyPath(DateTime date)
    {
        return Path.Combine(_directory, $"history-{date:yyyyMMdd}.json");
    }
}
