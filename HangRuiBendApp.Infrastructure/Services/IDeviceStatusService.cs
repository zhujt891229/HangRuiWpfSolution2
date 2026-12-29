using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 设备状态服务：维护顶部状态条显示的设备运行状态。
/// </summary>
public interface IDeviceStatusService
{
    /// <summary>获取当前的设备状态。</summary>
    /// <returns>当前设备状态快照。</returns>
    DeviceStatus GetCurrent();

    /// <summary>
    /// 设置为未连接状态。
    /// </summary>
    /// <param name="message">提示文字。</param>
    void SetDisconnected(string message = "Please check the PLC connection or communication settings.");

    /// <summary>
    /// 设置为运行状态。
    /// </summary>
    /// <param name="operationStep">当前作业步骤说明。</param>
    void SetRunning(string operationStep);

    /// <summary>
    /// 设置为故障状态。
    /// </summary>
    /// <param name="faultReason">故障原因说明。</param>
    void SetFault(string faultReason);
}
