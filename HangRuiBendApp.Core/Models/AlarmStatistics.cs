namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 报警统计信息，用于报警中心的概览卡片。
/// </summary>
public sealed class AlarmStatistics
{
    /// <summary>当前活动报警数量。</summary>
    public int ActiveCount { get; set; }

    /// <summary>历史报警总数。</summary>
    public int TotalCount { get; set; }

    /// <summary>提示级报警数量。</summary>
    public int InfoCount { get; set; }

    /// <summary>警告级报警数量。</summary>
    public int WarningCount { get; set; }

    /// <summary>故障级报警数量。</summary>
    public int FaultCount { get; set; }

    /// <summary>未确认报警数量。</summary>
    public int UnacknowledgedCount { get; set; }
}
