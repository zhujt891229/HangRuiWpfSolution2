namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 设备运行状态机取值，用于界面显示与逻辑判断。
/// </summary>
public enum MachineOperatingState
{
    /// <summary>未连接 PLC。</summary>
    Disconnected,

    /// <summary>已连接但处于空闲（未启动循环）状态。</summary>
    Idle,

    /// <summary>已就绪，允许启动加工循环。</summary>
    Ready,

    /// <summary>正在执行加工循环。</summary>
    Running,

    /// <summary>处于故障状态，需要处理后才能恢复。</summary>
    Fault
}
