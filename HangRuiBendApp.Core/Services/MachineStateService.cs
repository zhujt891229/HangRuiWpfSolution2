using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 设备状态服务实现：解析 PLC 点位、执行限位校验，并同步设备运行状态到设备状态栏。
/// </summary>
public sealed class MachineStateService : IMachineStateService
{
    /// <summary>设备状态栏服务，用于在顶部状态条显示运行/故障/断开。</summary>
    private readonly IDeviceStatusService _deviceStatusService;

    /// <summary>限位参数服务，用于判断压力、行程、角度是否越限。</summary>
    private readonly ILimitSettingsService _limitSettings;

    /// <summary>当前设备状态快照。</summary>
    private MachineStateSnapshot _current = new();

    /// <summary>上一次发布给设备状态栏的状态，用于避免重复发布相同内容。</summary>
    private DeviceRunState? _lastDeviceState;

    /// <summary>上一次发布给设备状态栏的文字说明。</summary>
    private string _lastDeviceMessage = string.Empty;

    /// <summary>
    /// 创建设备状态服务。
    /// </summary>
    /// <param name="deviceStatusService">设备状态栏服务。</param>
    /// <param name="limitSettings">限位参数服务。</param>
    public MachineStateService(IDeviceStatusService deviceStatusService, ILimitSettingsService limitSettings)
    {
        _deviceStatusService = deviceStatusService;
        _limitSettings = limitSettings;
    }

    /// <summary>当前最新的设备状态快照。</summary>
    public MachineStateSnapshot Current => _current;

    /// <summary>设备状态发生变化时触发的事件，参数为新的状态快照。</summary>
    public event EventHandler<MachineStateSnapshot>? StateChanged;

    /// <summary>
    /// 标记设备已连接，状态切换为空闲并发布到设备状态栏。
    /// </summary>
    /// <param name="message">界面显示的作业步骤说明。</param>
    public void SetConnected(string message = "PLC connected; waiting for acquisition data.")
    {
        _current = new MachineStateSnapshot
        {
            State = MachineOperatingState.Idle,
            Mode = "Auto",
            OperationStep = message
        };

        RaiseStateChanged();
        PublishDeviceStatus(DeviceRunState.Running, message);
    }

    /// <summary>
    /// 标记设备已断开，状态切换为未连接并发布到设备状态栏。
    /// </summary>
    /// <param name="message">界面显示的作业步骤说明。</param>
    public void SetDisconnected(string message = "Please check the PLC connection or communication settings.")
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

    /// <summary>
    /// 根据一批 PLC 点位读数刷新设备状态：先解析各点位，再依次判断急停、故障、限位越限与正常运行。
    /// </summary>
    /// <param name="readings">本次采集到的点位读数。</param>
    public void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings)
    {
        var y1 = GetDouble(readings, "Ram Stroke Y1");
        var x = GetDouble(readings, "X-axis Backgauge Position");
        var pressure = GetDouble(readings, "System Pressure");
        var currentAngle = GetDouble(readings, "Current Bend Angle");
        var targetAngle = GetDouble(readings, "Target Bend Angle");
        var servoEnabled = GetBool(readings, "Servo Enable");
        var cycleEnabled = GetBool(readings, "Cycle Enable");
        var emergencyStop = GetBool(readings, "E-Stop");
        var faultActive = GetBool(readings, "System Fault");
        var faultCode = GetString(readings, "Fault Code");

        MachineOperatingState state;
        string operationStep;
        string faultReason = string.Empty;

        if (emergencyStop)
        {
            state = MachineOperatingState.Fault;
            faultReason = "E-stop is pressed; please check the safety circuit.";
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
            operationStep = $"Automatic cycle running; current angle {currentAngle:F1}°, target angle {targetAngle:F1}°.";
        }
        else if (servoEnabled)
        {
            state = MachineOperatingState.Ready;
            operationStep = "Servo enabled; waiting for cycle start.";
        }
        else
        {
            state = MachineOperatingState.Idle;
            operationStep = "Servo disabled; machine on standby.";
        }

        _current = new MachineStateSnapshot
        {
            State = state,
            Mode = cycleEnabled ? "Auto" : "Manual",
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

    /// <summary>
    /// 逐项检查压力、行程与角度是否超出限位设置。
    /// </summary>
    /// <param name="y1">滑块位置。</param>
    /// <param name="x">X 轴位置。</param>
    /// <param name="pressure">系统压力。</param>
    /// <param name="currentAngle">当前弯曲角度。</param>
    /// <param name="targetAngle">目标弯曲角度。</param>
    /// <param name="reason">输出越限原因说明。</param>
    /// <returns>存在越限返回 true，否则返回 false。</returns>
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
            reason = $"System pressure out of limit: {pressure:F1} MPa, limit {limits.MaxPressure:F1} MPa.";
            return true;
        }

        if (y1 > limits.MaxY1Position)
        {
            reason = $"Ram stroke out of limit: {y1:F1} mm, limit {limits.MaxY1Position:F1} mm.";
            return true;
        }

        if (x > limits.MaxXPosition)
        {
            reason = $"X-axis position out of limit: {x:F1} mm, limit {limits.MaxXPosition:F1} mm.";
            return true;
        }

        if (Math.Abs(currentAngle) > limits.MaxBendAngle)
        {
            reason = $"Bend angle out of limit: {currentAngle:F1}°, limit {limits.MaxBendAngle:F1}°.";
            return true;
        }

        if (targetAngle > 0 && Math.Abs(currentAngle - targetAngle) > limits.MaxAngleDeviation)
        {
            reason = $"Angle deviation out of limit: current {currentAngle:F1}°, target {targetAngle:F1}°, allowed deviation {limits.MaxAngleDeviation:F1}°.";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    /// <summary>触发 <see cref="StateChanged"/> 事件，通知界面刷新状态显示。</summary>
    private void RaiseStateChanged()
    {
        StateChanged?.Invoke(this, _current);
    }

    /// <summary>
    /// 把最新状态发布到设备状态栏；内容未变化时不重复发布。
    /// </summary>
    /// <param name="state">设备运行状态。</param>
    /// <param name="message">状态文字说明。</param>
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

    /// <summary>
    /// 从点位读数中取数值，优先使用工程值，没有工程值时尝试转换原始值。
    /// </summary>
    /// <param name="readings">点位读数集合。</param>
    /// <param name="name">点位名称。</param>
    /// <returns>读取到的数值，缺失时返回 0。</returns>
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

    /// <summary>
    /// 从点位读数中取布尔值，原始值为布尔时直接使用，否则以工程值是否非零判断。
    /// </summary>
    /// <param name="readings">点位读数集合。</param>
    /// <param name="name">点位名称。</param>
    /// <returns>读取到的布尔值，缺失时返回 false。</returns>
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

    /// <summary>
    /// 从点位读数中取字符串值。
    /// </summary>
    /// <param name="readings">点位读数集合。</param>
    /// <param name="name">点位名称。</param>
    /// <returns>读取到的字符串，缺失时返回空字符串。</returns>
    private static string GetString(IReadOnlyList<PlcTagReadResult> readings, string name)
    {
        return readings.FirstOrDefault(item => item.Name == name)?.RawValue?.ToString() ?? string.Empty;
    }
}
