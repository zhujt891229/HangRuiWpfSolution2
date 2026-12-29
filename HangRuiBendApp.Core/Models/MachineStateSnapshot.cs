namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 设备状态快照：由 PLC 数据或模拟数据生成，界面据此刷新运行状态显示。
/// </summary>
public sealed class MachineStateSnapshot
{
    /// <summary>设备当前运行状态。</summary>
    public MachineOperatingState State { get; init; } = MachineOperatingState.Disconnected;

    /// <summary>当前运行模式描述，例如“手动”“自动”。</summary>
    public string Mode { get; init; } = "--";

    /// <summary>当前作业步骤的文字说明。</summary>
    public string OperationStep { get; init; } = "Waiting for PLC connection.";

    /// <summary>滑块（Y1 轴）当前位置。</summary>
    public double Y1Position { get; init; }

    /// <summary>送料轴（X 轴）当前位置。</summary>
    public double XPosition { get; init; }

    /// <summary>当前液压或气压压力值。</summary>
    public double Pressure { get; init; }

    /// <summary>当前折弯角度（度）。</summary>
    public double CurrentAngle { get; init; }

    /// <summary>目标折弯角度（度）。</summary>
    public double TargetAngle { get; init; }

    /// <summary>送料位置（mm）。</summary>
    public double FeedPosition { get; init; }

    /// <summary>伺服是否使能。</summary>
    public bool ServoEnabled { get; init; }

    /// <summary>加工循环是否使能。</summary>
    public bool CycleEnabled { get; init; }

    /// <summary>急停是否被按下。</summary>
    public bool EmergencyStop { get; init; }

    /// <summary>是否存在激活中的故障。</summary>
    public bool FaultActive { get; init; }

    /// <summary>故障代码。</summary>
    public string FaultCode { get; init; } = string.Empty;

    /// <summary>故障原因说明。</summary>
    public string FaultReason { get; init; } = string.Empty;

    /// <summary>该快照的生成时间。</summary>
    public DateTime UpdatedAt { get; init; } = DateTime.Now;
}
