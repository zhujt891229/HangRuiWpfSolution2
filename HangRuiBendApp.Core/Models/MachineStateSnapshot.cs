namespace HangRuiBendApp.Core.Models;

public sealed class MachineStateSnapshot
{
    public MachineOperatingState State { get; init; } = MachineOperatingState.Disconnected;

    public string Mode { get; init; } = "--";

    public string OperationStep { get; init; } = "等待连接 PLC。";

    public double Y1Position { get; init; }

    public double XPosition { get; init; }

    public double Pressure { get; init; }

    public double CurrentAngle { get; init; }

    public double TargetAngle { get; init; }

    public double FeedPosition { get; init; }

    public bool ServoEnabled { get; init; }

    public bool CycleEnabled { get; init; }

    public bool EmergencyStop { get; init; }

    public bool FaultActive { get; init; }

    public string FaultCode { get; init; } = string.Empty;

    public string FaultReason { get; init; } = string.Empty;

    public DateTime UpdatedAt { get; init; } = DateTime.Now;
}
