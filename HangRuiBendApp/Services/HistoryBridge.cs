using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;

namespace HangRuiBendApp.Services;

/// <summary>
/// 历史数据采集桥接器：订阅 PLC 变化事件，把数值点位写入历史服务。
/// 该桥接器放在主程序层，避免 Core 与 Communication 产生反向依赖。
/// </summary>
public sealed class HistoryBridge : IDisposable
{
    /// <summary>PLC 服务。</summary>
    private readonly IPlcService _plcService;

    /// <summary>历史数据服务。</summary>
    private readonly IHistoryService _historyService;

    /// <summary>
    /// 创建桥接器并订阅事件。
    /// </summary>
    /// <param name="plcService">PLC 服务。</param>
    /// <param name="historyService">历史数据服务。</param>
    public HistoryBridge(IPlcService plcService, IHistoryService historyService)
    {
        _plcService = plcService;
        _historyService = historyService;
        _plcService.TagsChanged += OnTagsChanged;
    }

    /// <summary>解除事件订阅。</summary>
    public void Dispose()
    {
        _plcService.TagsChanged -= OnTagsChanged;
    }

    /// <summary>
    /// PLC 点位变化回调：只记录可换算为数值的点位。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="readings">变化点位集合。</param>
    private void OnTagsChanged(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        var points = readings
            .Where(reading => reading.EngineeringValue.HasValue)
            .Select(reading => new HistoryDataPoint
            {
                TagName = reading.Name,
                Group = reading.Group,
                Value = reading.EngineeringValue!.Value,
                Unit = reading.Unit,
                Timestamp = reading.Timestamp
            })
            .ToList();

        if (points.Count > 0)
        {
            _historyService.Append(points);
        }
    }
}
