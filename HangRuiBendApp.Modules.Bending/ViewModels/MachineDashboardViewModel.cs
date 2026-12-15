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

public sealed class MachineDashboardViewModel : BindableBase, IDestructible
{
    private readonly IMachineService _machineService;
    private readonly IMachineStateService _machineStateService;
    private readonly IEventAggregator _eventAggregator;
    private readonly SubscriptionToken _statusToken;
    private double _nextTargetAngle = 90;
    private MachineStatus _status;
    private MachineStateSnapshot _snapshot;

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

    public MachineStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    public DelegateCommand RefreshCommand { get; }

    public DelegateCommand SimulateBendCommand { get; }

    public void Destroy()
    {
        _eventAggregator.GetEvent<MachineStatusChangedEvent>().Unsubscribe(_statusToken);
        _machineStateService.StateChanged -= OnMachineStateChanged;
    }

    private void Refresh()
    {
        Status = _machineService.GetStatus();
    }

    private void SimulateBend()
    {
        _nextTargetAngle = _nextTargetAngle >= 120 ? 30 : _nextTargetAngle + 30;
        _machineService.SetTargetAngle(_nextTargetAngle);
    }

    private void OnStatusChanged(MachineStatus status)
    {
        Status = status;
    }

    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() => Snapshot = snapshot);
    }
}
