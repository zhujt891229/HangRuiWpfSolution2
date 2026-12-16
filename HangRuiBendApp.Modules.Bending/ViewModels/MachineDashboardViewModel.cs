using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 设备总览 ViewModel：展示机床状态与设备实时快照，并提供模拟折弯操作。
/// </summary>
public sealed class MachineDashboardViewModel : BindableBase, IDestructible
{
    /// <summary>机床服务，提供机床状态。</summary>
    private readonly IMachineService _machineService;

    /// <summary>设备状态服务，提供 PLC 采集到的实时快照。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>Prism 事件总线，用于订阅机床状态变化。</summary>
    private readonly IEventAggregator _eventAggregator;

    /// <summary>机床状态事件的订阅令牌，销毁时用于退订。</summary>
    private readonly SubscriptionToken _statusToken;

    /// <summary>下一次模拟折弯的目标角度（度）。</summary>
    private double _nextTargetAngle = 90;

    /// <summary>当前机床状态。</summary>
    private MachineStatus _status;

    /// <summary>当前设备状态快照。</summary>
    private MachineStateSnapshot _snapshot;

    /// <summary>
    /// 创建 ViewModel、订阅状态变化并初始化显示数据。
    /// </summary>
    /// <param name="machineService">机床服务。</param>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="eventAggregator">Prism 事件总线。</param>
    public MachineDashboardViewModel(
        IMachineService machineService,
        IMachineStateService machineStateService,
        IEventAggregator eventAggregator)
    {
        _machineService = machineService;
        _machineStateService = machineStateService;
        _eventAggregator = eventAggregator;
        _status = machineService.GetStatus();
        _snapshot = machineStateService.Current;

        RefreshCommand = new DelegateCommand(Refresh);
        SimulateBendCommand = new DelegateCommand(SimulateBend);
        _statusToken = eventAggregator.GetEvent<MachineStatusChangedEvent>()
            .Subscribe(OnStatusChanged, ThreadOption.UIThread, false);
        _machineStateService.StateChanged += OnMachineStateChanged;
    }

    /// <summary>当前机床状态。</summary>
    public MachineStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    /// <summary>当前设备状态快照。</summary>
    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    /// <summary>刷新状态数据的命令。</summary>
    public DelegateCommand RefreshCommand { get; }

    /// <summary>模拟一次折弯动作的命令。</summary>
    public DelegateCommand SimulateBendCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _eventAggregator.GetEvent<MachineStatusChangedEvent>().Unsubscribe(_statusToken);
        _machineStateService.StateChanged -= OnMachineStateChanged;
    }

    /// <summary>重新读取机床状态。</summary>
    private void Refresh()
    {
        Status = _machineService.GetStatus();
    }

    /// <summary>模拟一次折弯：按 30° 递增目标角度并下发。</summary>
    private void SimulateBend()
    {
        _nextTargetAngle = _nextTargetAngle >= 120 ? 30 : _nextTargetAngle + 30;
        _machineService.SetTargetAngle(_nextTargetAngle);
    }

    /// <summary>
    /// 机床状态变化回调：刷新界面显示。
    /// </summary>
    /// <param name="status">新的机床状态。</param>
    private void OnStatusChanged(MachineStatus status)
    {
        Status = status;
    }

    /// <summary>
    /// 设备状态变化回调：切换到 UI 线程刷新快照。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="snapshot">新的设备状态快照。</param>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() => Snapshot = snapshot);
    }
}
