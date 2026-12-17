namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 一条历史数据采样点，用于趋势图与历史回放。
/// </summary>
public sealed class HistoryDataPoint
{
    /// <summary>采样时间。</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>点位名称。</summary>
    public string TagName { get; set; } = string.Empty;

    /// <summary>点位分组。</summary>
    public string Group { get; set; } = string.Empty;

    /// <summary>工程值。</summary>
    public double Value { get; set; }

    /// <summary>单位。</summary>
    public string Unit { get; set; } = string.Empty;
}
