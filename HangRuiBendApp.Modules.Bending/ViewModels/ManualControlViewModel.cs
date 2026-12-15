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

public sealed class ManualControlViewModel : BindableBase, IDestructible
{
    private readonly IPlcService _plcService;
    private readonly IMachineStateService _machineStateService;
    private readonly IAuthService _authService;
    private readonly IOperationLogService _operationLogService;
    private readonly List<AsyncDelegateCommand> _commands = new();
    private MachineStateSnapshot _snapshot;
    private bool _isConnected;
    private string _statusMessage = "请先连接 PLC 并使能伺服后再进行手动操作。";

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
        JogY1UpCommand = CreateCommand(() => PulseAsync("滑块点动上行", "滑块上行点动已下发。"), CanMove);
        JogY1DownCommand = CreateCommand(() => PulseAsync("滑块点动下行", "滑块下行点动已下发。"), CanMove);
        JogXForwardCommand = CreateCommand(() => PulseAsync("X轴点动前进", "X轴前进点动已下发。"), CanMove);
        JogXBackwardCommand = CreateCommand(() => PulseAsync("X轴点动后退", "X轴后退点动已下发。"), CanMove);
        ClampCommand = CreateCommand(() => PulseAsync("夹紧", "夹紧指令已下发。"), CanMove);
        UnclampCommand = CreateCommand(() => PulseAsync("松开", "松开指令已下发。"), CanMove);
        SingleStepCommand = CreateCommand(() => PulseAsync("单步执行", "单步执行指令已下发。"), CanMove);
        HomeCommand = CreateCommand(() => PulseAsync("回零", "回零指令已下发。"), CanMove);
        StopCommand = CreateCommand(() => PulseAsync("停止", "停止指令已下发。"), CanStop);
        ResetFaultCommand = CreateCommand(() => PulseAsync("故障复位", "故障复位指令已下发。"), CanResetFault);

        _plcService.ConnectionChanged += OnConnectionChanged;
        _machineStateService.StateChanged += OnMachineStateChanged;
        _authService.AuthChanged += OnAuthChanged;
    }

    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string SafetyHint =>
        Snapshot.EmergencyStop
            ? "急停已按下，禁止所有运动指令。"
            : Snapshot.FaultActive
                ? "设备处于故障状态，请先复位故障。"
                : Snapshot.CycleEnabled
                    ? "自动循环运行中，禁止手动点动。"
                    : Snapshot.ServoEnabled
                        ? "伺服已使能，可以执行手动操作。"
                        : "伺服未使能，请先打开伺服使能。";

    public AsyncDelegateCommand ServoEnableCommand { get; }

    public AsyncDelegateCommand ServoDisableCommand { get; }

    public AsyncDelegateCommand CycleEnableCommand { get; }

    public AsyncDelegateCommand CycleDisableCommand { get; }

    public AsyncDelegateCommand JogY1UpCommand { get; }

    public AsyncDelegateCommand JogY1DownCommand { get; }

    public AsyncDelegateCommand JogXForwardCommand { get; }

    public AsyncDelegateCommand JogXBackwardCommand { get; }

    public AsyncDelegateCommand ClampCommand { get; }

    public AsyncDelegateCommand UnclampCommand { get; }

    public AsyncDelegateCommand SingleStepCommand { get; }

    public AsyncDelegateCommand HomeCommand { get; }

    public AsyncDelegateCommand StopCommand { get; }

    public AsyncDelegateCommand ResetFaultCommand { get; }

    public void Destroy()
    {
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    private AsyncDelegateCommand CreateCommand(Func<Task> execute, Func<bool> canExecute)
    {
        var command = new AsyncDelegateCommand(execute, canExecute);
        _commands.Add(command);
        return command;
    }

    private bool HasControlPermission() => _authService.HasPermission(Permission.ManualControl);

    private bool CanEnableServo() => HasControlPermission() && IsConnected && !Snapshot.FaultActive && !Snapshot.EmergencyStop;

    private bool CanDisableServo() => HasControlPermission() && IsConnected;

    private bool CanEnableCycle() =>
        HasControlPermission() && IsConnected && Snapshot.ServoEnabled && !Snapshot.CycleEnabled && !Snapshot.FaultActive && !Snapshot.EmergencyStop;

    private bool CanDisableCycle() => HasControlPermission() && IsConnected && Snapshot.CycleEnabled;

    private bool CanMove() =>
        HasControlPermission() && IsConnected && Snapshot.ServoEnabled && !Snapshot.CycleEnabled && !Snapshot.FaultActive && !Snapshot.EmergencyStop;

    private bool CanStop() => HasControlPermission() && IsConnected;

    private bool CanResetFault() => HasControlPermission() && IsConnected && Snapshot.FaultActive && !Snapshot.EmergencyStop;

    private async Task SetServoEnableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("伺服使能", true), "伺服使能已下发。", "开启伺服使能");
    }

    private async Task SetServoDisableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("伺服使能", false), "伺服使能已关闭。", "关闭伺服使能");
    }

    private async Task SetCycleEnableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("循环使能", true), "循环使能已下发。", "开启循环使能");
    }

    private async Task SetCycleDisableAsync()
    {
        await ExecuteAsync(() => WriteBoolAsync("循环使能", false), "循环使能已关闭。", "关闭循环使能");
    }

    private async Task PulseAsync(string tagName, string message)
    {
        await ExecuteAsync(async () =>
        {
            await WriteBoolAsync(tagName, true);
            await Task.Delay(150);
            await WriteBoolAsync(tagName, false);
        }, message, tagName);
    }

    private async Task ExecuteAsync(Func<Task> action, string successMessage, string logCategory)
    {
        try
        {
            await action();
            StatusMessage = successMessage;
            _operationLogService.Log("手动控制", $"{logCategory}：{successMessage}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"操作失败：{ex.Message}";
            _operationLogService.Log("手动控制", $"{logCategory}失败：{ex.Message}", "错误");
        }
    }

    private async Task WriteBoolAsync(string tagName, bool value)
    {
        var tag = _plcService.Tags.FirstOrDefault(item => item.Name == tagName);
        if (tag is null)
        {
            throw new InvalidOperationException($"点位“{tagName}”不存在，请检查点位表。");
        }

        if (tag.Access is not (TagAccess.Write or TagAccess.ReadWrite))
        {
            throw new InvalidOperationException($"点位“{tagName}”未配置为可写。");
        }

        await _plcService.WriteAsync(tag, value);
    }

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            StatusMessage = e.Message;
            RaiseCommands();
        });
    }

    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;
            RaisePropertyChanged(nameof(SafetyHint));
            RaiseCommands();
        });
    }

    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            RaisePropertyChanged(nameof(SafetyHint));
            RaiseCommands();
        });
    }

    private void RaiseCommands()
    {
        foreach (var command in _commands)
        {
            command.RaiseCanExecuteChanged();
        }
    }
}
