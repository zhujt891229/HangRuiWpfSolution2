using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 设备状态服务：把 PLC 采集到的点位数据转换为统一的设备状态快照。
/// </summary>
public interface IMachineStateService
{
    /// <summary>当前最新的设备状态快照。</summary>
    MachineStateSnapshot Current { get; }

    /// <summary>设备状态发生变化时触发的事件，参数为新的状态快照。</summary>
    event EventHandler<MachineStateSnapshot>? StateChanged;

    /// <summary>
    /// 标记设备已连接。
    /// </summary>
    /// <param name="message">界面显示的作业步骤说明。</param>
    void SetConnected(string message = "PLC connected; waiting for acquisition data.");

    /// <summary>
    /// 标记设备已断开。
    /// </summary>
    /// <param name="message">界面显示的作业步骤说明。</param>
    void SetDisconnected(string message = "Please check the PLC connection or communication settings.");

    /// <summary>
    /// 根据一批 PLC 点位读数刷新设备状态。
    /// </summary>
    /// <param name="readings">本次采集到的点位读数。</param>
    void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings);
}
