using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Core.Services;

public sealed class MachineStateService : IMachineStateService
{
    private readonly IDeviceStatusService _deviceStatusService;
    private readonly ILimitSettingsService _limitSettings;
    private MachineStateSnapshot _current = new();
    private DeviceRunState? _lastDeviceState;
    private string _lastDeviceMessage = string.Empty;

    public MachineStateService(IDeviceStatusService deviceStatusService, ILimitSettingsService limitSettings)
    {
        _deviceStatusService = deviceStatusService;
        _limitSettings = limitSettings;
    }

    public MachineStateSnapshot Current => _current;

    public event EventHandler<MachineStateSnapshot>? StateChanged;

    public void SetConnected(string message = "PLC 已连接，等待采集数据。")
    {
        _current = new MachineStateSnapshot
        {
            State = MachineOperatingState.Idle,
            Mode = "自动",
            OperationStep = message
        };

        RaiseStateChanged();
        PublishDeviceStatus(DeviceRunState.Running, message);
    }

    public void SetDisconnected(string message = "请检查 PLC 连接或通信设置。")
    {
        _current = new MachineStateSnapshot
        {
            State = MachineOperatingState.Disconnected,
            Mode = "--",
            OperationStep = message
        };

        RaiseStateChanged();
        PublishDeviceStatus(DeviceRunState.Disconnected, message);
    }

    public void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings)
    {
        var y1 = GetDouble(readings, "滑块行程Y1");
        var x = GetDouble(readings, "X轴后挡料位置");
        var pressure = GetDouble(readings, "系统压力");
        var currentAngle = GetDouble(readings, "当前弯曲角度");
        var targetAngle = GetDouble(readings, "目标弯曲角度");
        var servoEnabled = GetBool(readings, "伺服使能");
        var cycleEnabled = GetBool(readings, "循环使能");
        var emergencyStop = GetBool(readings, "急停");
        var faultActive = GetBool(readings, "系统故障");
        var faultCode = GetString(readings, "故障代码");

        MachineOperatingState state;
        string operationStep;
        string faultReason = string.Empty;

        if (emergencyStop)
        {
            state = MachineOperatingState.Fault;
            faultReason = "急停已按下，请检查安全回路。";
            operationStep = faultReason;
        }
        else if (faultActive)
        {
            state = MachineOperatingState.Fault;
            faultReason = FaultReasonMapper.Map(faultCode);
            operationStep = faultReason;
        }
        else if (TryDetectLimitViolation(y1, x, pressure, currentAngle, targetAngle, out var limitReason))
        {
            state = MachineOperatingState.Fault;
            faultReason = limitReason;
            faultCode = "LIMIT";
            operationStep = limitReason;
        }
        else if (cycleEnabled)
        {
            state = MachineOperatingState.Running;
            operationStep = $"自动循环中，当前角度 {currentAngle:F1}°，目标角度 {targetAngle:F1}°。";
        }
        else if (servoEnabled)
        {
            state = MachineOperatingState.Ready;
            operationStep = "伺服已使能，等待循环启动。";
        }
        else
        {
            state = MachineOperatingState.Idle;
            operationStep = "伺服未使能，设备待机。";
        }

        _current = new MachineStateSnapshot
        {
            State = state,
            Mode = cycleEnabled ? "自动" : "手动",
            OperationStep = operationStep,
            Y1Position = y1,
            XPosition = x,
            Pressure = pressure,
            CurrentAngle = currentAngle,
            TargetAngle = targetAngle,
            ServoEnabled = servoEnabled,
            CycleEnabled = cycleEnabled,
            EmergencyStop = emergencyStop,
            FaultActive = faultActive || emergencyStop,
            FaultCode = faultCode,
            FaultReason = faultReason
        };

        RaiseStateChanged();

        if (state == MachineOperatingState.Fault)
        {
            PublishDeviceStatus(DeviceRunState.Fault, faultReason);
        }
        else
        {
            PublishDeviceStatus(DeviceRunState.Running, operationStep);
        }
    }

    private bool TryDetectLimitViolation(
        double y1,
        double x,
        double pressure,
        double currentAngle,
        double targetAngle,
        out string reason)
    {
        var limits = _limitSettings.Settings;

        if (pressure > limits.MaxPressure)
        {
            reason = $"系统压力越限：{pressure:F1} MPa，上限 {limits.MaxPressure:F1} MPa。";
            return true;
        }

        if (y1 > limits.MaxY1Position)
        {
            reason = $"滑块行程越限：{y1:F1} mm，上限 {limits.MaxY1Position:F1} mm。";
            return true;
        }

        if (x > limits.MaxXPosition)
        {
            reason = $"X 轴位置越限：{x:F1} mm，上限 {limits.MaxXPosition:F1} mm。";
            return true;
        }

        if (Math.Abs(currentAngle) > limits.MaxBendAngle)
        {
            reason = $"弯曲角度越限：{currentAngle:F1}°，上限 {limits.MaxBendAngle:F1}°。";
            return true;
        }

        if (targetAngle > 0 && Math.Abs(currentAngle - targetAngle) > limits.MaxAngleDeviation)
        {
            reason = $"角度偏差越限：当前 {currentAngle:F1}°，目标 {targetAngle:F1}°，允许偏差 {limits.MaxAngleDeviation:F1}°。";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    private void RaiseStateChanged()
    {
        StateChanged?.Invoke(this, _current);
    }

    private void PublishDeviceStatus(DeviceRunState state, string message)
    {
        if (_lastDeviceState == state && _lastDeviceMessage == message)
        {
            return;
        }

        _lastDeviceState = state;
        _lastDeviceMessage = message;

        switch (state)
        {
            case DeviceRunState.Fault:
                _deviceStatusService.SetFault(message);
                break;
            case DeviceRunState.Disconnected:
                _deviceStatusService.SetDisconnected(message);
                break;
            default:
                _deviceStatusService.SetRunning(message);
                break;
        }
    }

    private static double GetDouble(IReadOnlyList<PlcTagReadResult> readings, string name)
    {
        var reading = readings.FirstOrDefault(item => item.Name == name);
        if (reading is null)
        {
            return 0;
        }

        if (reading.EngineeringValue.HasValue)
        {
            return reading.EngineeringValue.Value;
        }

        return reading.RawValue is null ? 0 : Convert.ToDouble(reading.RawValue);
    }

    private static bool GetBool(IReadOnlyList<PlcTagReadResult> readings, string name)
    {
        var reading = readings.FirstOrDefault(item => item.Name == name);
        if (reading is null)
        {
            return false;
        }

        if (reading.RawValue is bool value)
        {
            return value;
        }

        return reading.EngineeringValue.GetValueOrDefault() != 0;
    }

    private static string GetString(IReadOnlyList<PlcTagReadResult> readings, string name)
    {
        return readings.FirstOrDefault(item => item.Name == name)?.RawValue?.ToString() ?? string.Empty;
    }
}
