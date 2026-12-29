using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 手动控制 ViewModel：下发伺服使能、循环使能、点动与夹紧等手动指令。
/// 所有指令均结合登录权限、连接状态与设备安全条件进行可用性判断。
/// </summary>
public sealed class ManualControlViewModel : BindableBase, IDestructible
{
    /// <summary>PLC 通信服务，用于下发指令。</summary>
    private readonly IPlcService _plcService;

    /// <summary>设备状态服务，提供安全判断依据。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>认证服务，用于校验手动操作权限。</summary>
    private readonly IAuthService _authService;

    /// <summary>操作日志服务，用于记录手动操作历史。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>本页面创建的全部命令，便于统一刷新可用状态。</summary>
    private readonly List<AsyncDelegateCommand> _commands = new();

    /// <summary>当前设备状态快照。</summary>
    private MachineStateSnapshot _snapshot;

    /// <summary>当前是否已连接 PLC。</summary>
    private bool _isConnected;

    /// <summary>状态提示文字。</summary>
    private string _statusMessage = "Please connect the PLC and enable the servo before manual operation.";

    /// <summary>
    /// 创建 ViewModel、注册手动操作命令并订阅状态变化。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    public ManualControlViewModel(
        IPlcService plcService,
        IMachineStateService machineStateService,
        IAuthService authService,
        IOperationLogService operationLogService)
    {
        _plcService = plcService;
        _machineStateService = machineStateService;
        _authService = authService;
        _operationLogService = operationLogService;
        _snapshot = machineStateService.Current;
        _isConnected = plcService.IsConnected;

        ServoEnableCommand = CreateCommand(SetServoEnableAsync, CanEnableServo);
        ServoDisableCommand = CreateCommand(SetServoDisableAsync, CanDisableServo);
        CycleEnableCommand = CreateCommand(SetCycleEnableAsync, CanEnableCycle);
        CycleDisableCommand = CreateCommand(SetCycleDisableAsync, CanDisableCycle);
        JogY1UpCommand = CreateCommand(() => PulseAsync("Ram Jog Up", "Ram jog up command sent."), CanMove);
        JogY1DownCommand = CreateCommand(() => PulseAsync("Ram Jog Down", "Ram jog down command sent."), CanMove);
        JogXForwardCommand = CreateCommand(() => PulseAsync("X-axis Jog Forward", "X-axis forward jog command sent."), CanMove);
        JogXBackwardCommand = CreateCommand(() => PulseAsync("X-axis Jog Backward", "X-axis backward jog command sent."), CanMove);
        ClampCommand = CreateCommand(() => PulseAsync("Clamp", "Clamp command sent."), CanMove);
        UnclampCommand = CreateCommand(() => PulseAsync("Unclamp", "Unclamp command sent."), CanMove);
        SingleStepCommand = CreateCommand(() => PulseAsync("Single Step", "Single-step command sent."), CanMove);
        HomeCommand = CreateCommand(() => PulseAsync("Home", "Homing command sent."), CanMove);
        StopCommand = CreateCommand(() => PulseAsync("Stop", "Stop command sent."), CanStop);
        ResetFaultCommand = CreateCommand(() => PulseAsync("Fault Reset", "Fault reset command sent."), CanResetFault);

        _plcService.ConnectionChanged += OnConnectionChanged;
        _machineStateService.StateChanged += OnMachineStateChanged;
        _authService.AuthChanged += OnAuthChanged;
    }

    /// <summary>当前设备状态快照。</summary>
    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    /// <summary>当前是否已连接 PLC。</summary>
    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    /// <summary>状态提示文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>安全提示文字：依据急停、故障、循环与使能状态给出不同提示。</summary>
    public string SafetyHint =>
        Snapshot.EmergencyStop
            ? "E-stop is pressed; all motion commands are disabled."
            : Snapshot.FaultActive
                ? "Machine is in fault state; please reset the fault first."
                : Snapshot.CycleEnabled
                    ? "Manual jog is disabled during automatic cycle."
                    : Snapshot.ServoEnabled
                        ? "Servo enabled; manual operation is available."
                        : "Servo is disabled; please enable the servo first.";

    /// <summary>开启伺服使能的命令。</summary>
    public AsyncDelegateCommand ServoEnableCommand { get; }

    /// <summary>关闭伺服使能的命令。</summary>
    public AsyncDelegateCommand ServoDisableCommand { get; }

    /// <summary>开启循环使能的命令。</summary>
    public AsyncDelegateCommand CycleEnableCommand { get; }

    /// <summary>关闭循环使能的命令。</summary>
    public AsyncDelegateCommand CycleDisableCommand { get; }

    /// <summary>滑块上行点动的命令。</summary>
    public AsyncDelegateCommand JogY1UpCommand { get; }

    /// <summary>滑块下行点动的命令。</summary>
    public AsyncDelegateCommand JogY1DownCommand { get; }

    /// <summary>X 轴前进点动的命令。</summary>
    public AsyncDelegateCommand JogXForwardCommand { get; }

    /// <summary>X 轴后退点动的命令。</summary>
    public AsyncDelegateCommand JogXBackwardCommand { get; }

    /// <summary>夹紧指令的命令。</summary>
    public AsyncDelegateCommand ClampCommand { get; }

    /// <summary>松开指令的命令。</summary>
    public AsyncDelegateCommand UnclampCommand { get; }

    /// <summary>单步执行的命令。</summary>
    public AsyncDelegateCommand SingleStepCommand { get; }

    /// <summary>回零指令的命令。</summary>
    public AsyncDelegateCommand HomeCommand { get; }

    /// <summary>停止指令的命令。</summary>
    public AsyncDelegateCommand StopCommand { get; }

    /// <summary>故障复位的命令。</summary>
    public AsyncDelegateCommand ResetFaultCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>
    /// 创建并登记命令，便于统一刷新可用状态。
    /// </summary>
    /// <param name="execute">命令执行逻辑。</param>
    /// <param name="canExecute">命令可用性判断逻辑。</param>
    /// <returns>创建好的异步命令。</returns>
    private AsyncDelegateCommand CreateCommand(Func<Task> execute, Func<bool> canExecute)
    {
        var command = new AsyncDelegateCommand(execute, canExecute);
        _commands.Add(command);
        return command;
    }

    /// <summary>判断当前用户是否具备手动控制权限。</summary>
    /// <returns>具备权限返回 true。</returns>
    private bool HasControlPermission() => _authService.HasPermission(Permission.ManualControl);

    /// <summary>是否允许开启伺服使能。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanEnableServo() => HasControlPermission() && IsConnected && !Snapshot.FaultActive && !Snapshot.EmergencyStop;

    /// <summary>是否允许关闭伺服使能。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanDisableServo() => HasControlPermission() && IsConnected;

    /// <summary>是否允许开启循环使能（危险操作，需细粒度权限且设备安全）。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanEnableCycle() =>
        HasControlPermission()
        && _authService.HasPermission(Permission.WriteDangerousAction)
        && IsConnected && Snapshot.ServoEnabled && !Snapshot.CycleEnabled && !Snapshot.FaultActive && !Snapshot.EmergencyStop;

    /// <summary>是否允许关闭循环使能。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanDisableCycle() => HasControlPermission() && IsConnected && Snapshot.CycleEnabled;

    /// <summary>是否允许执行点动类运动指令。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanMove() =>
        HasControlPermission() && IsConnected && Snapshot.ServoEnabled && !Snapshot.CycleEnabled && !Snapshot.FaultActive && !Snapshot.EmergencyStop;

    /// <summary>是否允许执行停止指令。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanStop() => HasControlPermission() && IsConnected;

    /// <summary>是否允许故障复位（危险操作，急停状态下禁止）。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanResetFault() =>
        HasControlPermission()
        && _authService.HasPermission(Permission.WriteDangerousAction)
        && IsConnected && Snapshot.FaultActive && !Snapshot.EmergencyStop;

    /// <summary>开启伺服使能。</summary>
    private async Task SetServoEnableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("Servo Enable", true), "Servo enable command sent.", "Enable Servo");
    }

    /// <summary>关闭伺服使能。</summary>
    private async Task SetServoDisableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("Servo Enable", false), "Servo disabled.", "Disable Servo");
    }

    /// <summary>开启循环使能。</summary>
    private async Task SetCycleEnableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("Cycle Enable", true), "Cycle enable command sent.", "Enable Cycle");
    }

    /// <summary>关闭循环使能。</summary>
    private async Task SetCycleDisableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("Cycle Enable", false), "Cycle disabled.", "Disable Cycle");
    }

    /// <summary>
    /// 以“置位后复位”的方式下发脉冲型指令。
    /// </summary>
    /// <param name="tagName">目标点位名称。</param>
    /// <param name="message">成功提示文字。</param>
    private async Task PulseAsync(string tagName, string message)
    {
        await ExecuteAsync(async () =>
        {
            await WriteBoolAsync(tagName, true);
            await Task.Delay(150);
            await WriteBoolAsync(tagName, false);
        }, message, tagName);
    }

    /// <summary>
    /// 统一执行手动操作：捕获异常、更新提示并写入操作日志。
    /// </summary>
    /// <param name="action">实际执行的动作。</param>
    /// <param name="successMessage">成功提示文字。</param>
    /// <param name="logCategory">日志分类。</param>
    private async Task ExecuteAsync(Func<Task> action, string successMessage, string logCategory)
    {
        try
        {
            await action();
            StatusMessage = successMessage;
            _operationLogService.Log("Manual Control", $"{logCategory}：{successMessage}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Operation failed: {ex.Message}";
            _operationLogService.Log("Manual Control", $"{logCategory}: {ex.Message}", "Error");
        }
    }

    /// <summary>
    /// 向指定布尔点位写入值，写入前校验点位存在且可写。
    /// </summary>
    /// <param name="tagName">点位名称。</param>
    /// <param name="value">待写入值。</param>
    private async Task WriteBoolAsync(string tagName, bool value)
    {
        var tag = _plcService.Tags.FirstOrDefault(item => item.Name == tagName);
        if (tag is null)
        {
            throw new InvalidOperationException($"Point \"{tagName}\" does not exist. Check the point table.");
        }

        if (tag.Access is not (TagAccess.Write or TagAccess.ReadWrite))
        {
            throw new InvalidOperationException($"Point \"{tagName}\" is not configured as writable.");
        }

        await _plcService.WriteAsync(tag, value);
    }

    /// <summary>
    /// 连接状态变化回调：刷新界面并更新命令可用状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">连接状态事件参数。</param>
    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            StatusMessage = e.Message;
            RaiseCommands();
        });
    }

    /// <summary>
    /// 设备状态变化回调：刷新快照、安全提示与命令可用状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="snapshot">新的设备状态快照。</param>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;
            RaisePropertyChanged(nameof(SafetyHint));
            RaiseCommands();
        });
    }

    /// <summary>
    /// 登录状态变化回调：按最新权限刷新命令可用状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            RaisePropertyChanged(nameof(SafetyHint));
            RaiseCommands();
        });
    }

    /// <summary>刷新全部命令的可用状态。</summary>
    private void RaiseCommands()
    {
        foreach (var command in _commands)
        {
            command.RaiseCanExecuteChanged();
        }
    }
}
