using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 工序状态服务：根据 PLC 点位反馈推断当前生产阶段，并记录节拍。
/// </summary>
/// <remarks>
/// 本服务只读点位，不下发任何机构控制指令；自动工序仍由 PLC 主控。
/// </remarks>
public interface IProductionFlowService
{
    /// <summary>当前生产节拍快照。</summary>
    ProductionCycleSnapshot Current { get; }

    /// <summary>工序状态发生变化时触发。</summary>
    event EventHandler<ProductionCycleSnapshot>? StateChanged;

    /// <summary>
    /// 使用一轮 PLC 点位读数更新工序状态。
    /// </summary>
    /// <param name="readings">本轮点位读数。</param>
    void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings);

    /// <summary>清空工序状态与阶段历史。</summary>
    void Reset();
}
