using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class CommunicationDiagnosticsViewModel : BindableBase, IDestructible
{
    private readonly IPlcService _plcService;
    private readonly IMachineStateService _machineStateService;
    private bool _isConnected;
    private string _connectionMessage = "尚未连接 PLC。";
    private string _statusMessage = "可连接 PLC 后逐点核对地址、类型与量程。";

    public CommunicationDiagnosticsViewModel(
        IPlcService plcService,
        IMachineStateService machineStateService)
    {
        _plcService = plcService;
        _machineStateService = machineStateService;

        var settings = _plcService.Settings;
        Ip = settings.Ip;
        CpuType = settings.CpuType;
        Rack = settings.Rack;
        Slot = settings.Slot;
        PollIntervalMs = settings.PollIntervalMs;

        Tags = new ObservableCollection<TagMonitorItem>(
            _plcService.Tags.Select(tag => new TagMonitorItem(tag)));

        ConnectCommand = new AsyncDelegateCommand(ConnectAsync, () => !_plcService.IsConnected);
        DisconnectCommand = new DelegateCommand(Disconnect, () => _plcService.IsConnected);
        StartPollingCommand = new DelegateCommand(StartPolling, () => _plcService.IsConnected);
        StopPollingCommand = new DelegateCommand(StopPolling);
        RefreshCommand = new AsyncDelegateCommand(RefreshAsync, () => _plcService.IsConnected);

        _plcService.ConnectionChanged += OnConnectionChanged;
        _plcService.TagsUpdated += OnTagsUpdated;
    }

    public string Ip { get; }

    public string CpuType { get; }

    public short Rack { get; }

    public short Slot { get; }

    public int PollIntervalMs { get; }

    public string ConnectionText =>
        $"IP：{Ip}   CPU：{CpuType}   机架/槽位：{Rack}/{Slot}   采集周期：{PollIntervalMs} ms";

    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    public string ConnectionMessage
    {
        get => _connectionMessage;
        private set => SetProperty(ref _connectionMessage, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ObservableCollection<TagMonitorItem> Tags { get; }

    public AsyncDelegateCommand ConnectCommand { get; }

    public DelegateCommand DisconnectCommand { get; }

    public DelegateCommand StartPollingCommand { get; }

    public DelegateCommand StopPollingCommand { get; }

    public AsyncDelegateCommand RefreshCommand { get; }

    public void Destroy()
    {
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _plcService.TagsUpdated -= OnTagsUpdated;
    }

    private async Task ConnectAsync()
    {
        try
        {
            StatusMessage = "正在连接 PLC...";
            await _plcService.ConnectAsync();
            _plcService.StartPolling();
        }
        catch (Exception ex)
        {
            StatusMessage = $"连接失败：{ex.Message}";
        }
    }

    private void Disconnect()
    {
        _plcService.Disconnect();
        StatusMessage = "已断开 PLC 连接。";
    }

    private void StartPolling()
    {
        _plcService.StartPolling();
        StatusMessage = $"已启动周期采集，周期 {PollIntervalMs} ms。";
    }

    private void StopPolling()
    {
        _plcService.StopPolling();
        StatusMessage = "已停止周期采集。";
    }

    private async Task RefreshAsync()
    {
        try
        {
            var readings = await _plcService.ReadBatchAsync(_plcService.Tags);
            ApplyReadings(readings);
            StatusMessage = $"已刷新 {readings.Count} 个点位。";
        }
        catch (Exception ex)
        {
            StatusMessage = $"刷新失败：{ex.Message}";
        }
    }

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            ConnectionMessage = e.Message;
            StatusMessage = e.Message;

            if (e.IsConnected)
            {
                _machineStateService.SetConnected(e.Message);
            }
            else
            {
                _machineStateService.SetDisconnected(e.Message);
            }

            RaiseCommands();
        });
    }

    private void OnTagsUpdated(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        Application.Current.Dispatcher.Invoke(() => ApplyReadings(readings));
    }

    private void ApplyReadings(IReadOnlyList<PlcTagReadResult> readings)
    {
        foreach (var reading in readings)
        {
            var item = Tags.FirstOrDefault(tag => tag.Name == reading.Name);
            item?.Update(reading);
        }

        _machineStateService.UpdateFromTags(readings);
    }

    private void RaiseCommands()
    {
        ConnectCommand.RaiseCanExecuteChanged();
        DisconnectCommand.RaiseCanExecuteChanged();
        StartPollingCommand.RaiseCanExecuteChanged();
        StopPollingCommand.RaiseCanExecuteChanged();
        RefreshCommand.RaiseCanExecuteChanged();
    }
}
