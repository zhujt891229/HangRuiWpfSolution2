namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 设备运行状态枚举，用于顶部状态条显示。
/// </summary>
public enum DeviceRunState
{
    /// <summary>未连接。</summary>
    Disconnected,

    /// <summary>运行中。</summary>
    Running,

    /// <summary>故障。</summary>
    Fault
}

/// <summary>
/// 设备状态：描述当前运行状态、作业步骤与故障信息。
/// </summary>
public sealed class DeviceStatus
{
    /// <summary>设备运行状态。</summary>
    public DeviceRunState State { get; init; } = DeviceRunState.Disconnected;

    /// <summary>当前作业步骤说明。</summary>
    public string OperationStep { get; init; } = string.Empty;

    /// <summary>故障原因说明。</summary>
    public string FaultReason { get; init; } = string.Empty;

    /// <summary>状态提示文字。</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>状态更新时间。</summary>
    public DateTime UpdatedAt { get; init; } = DateTime.Now;
}
