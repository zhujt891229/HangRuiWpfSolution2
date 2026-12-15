namespace HangRuiBendApp.Infrastructure.Models;

public sealed class MachineStatus
{
    public string State { get; init; } = "待机";

    public double RamPosition { get; init; }

    public double TargetAngle { get; init; }

    public double Pressure { get; init; }

    public DateTime UpdatedAt { get; init; } = DateTime.Now;

    public string Message { get; init; } = string.Empty;
}
