using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 历史数据服务：记录点位采样值，并提供趋势查询。
/// </summary>
public interface IHistoryService
{
    /// <summary>记录一批采样点。</summary>
    /// <param name="points">采样点集合。</param>
    void Append(IEnumerable<HistoryDataPoint> points);

    /// <summary>查询指定点位在时间范围内的历史值。</summary>
    /// <param name="tagName">点位名称。</param>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="maxPoints">最大返回点数。</param>
    /// <returns>按时间升序排列的历史采样点。</returns>
    IReadOnlyList<HistoryDataPoint> Query(string tagName, DateTime from, DateTime to, int maxPoints = 2000);

    /// <summary>查询时间范围内全部点位的历史值。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="maxPoints">最大返回点数。</param>
    /// <returns>按时间升序排列的历史采样点。</returns>
    IReadOnlyList<HistoryDataPoint> QueryAll(DateTime from, DateTime to, int maxPoints = 5000);

    /// <summary>清理指定日期之前的历史文件。</summary>
    /// <param name="before">保留边界，早于该日期的文件将被删除。</param>
    void PurgeBefore(DateTime before);
}
