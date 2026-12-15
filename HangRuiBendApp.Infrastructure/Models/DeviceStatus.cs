namespace HangRuiBendApp.Infrastructure.Models;

public enum DeviceRunState
{
    Disconnected,
    Running,
    Fault
}

public sealed class DeviceStatus
{
    public DeviceRunState State { get; init; } = DeviceRunState.Disconnected;

    public string OperationStep { get; init; } = string.Empty;

    public string FaultReason { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public DateTime UpdatedAt { get; init; } = DateTime.Now;
}
