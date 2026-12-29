using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 通信诊断 ViewModel：管理 PLC 连接、周期采集与点位实时值显示。
/// </summary>
public sealed class CommunicationDiagnosticsViewModel : BindableBase, IDestructible
{
    /// <summary>PLC 通信服务。</summary>
    private readonly IPlcService _plcService;

    /// <summary>设备状态服务，用于把采集到的点位同步为设备状态。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>工序状态服务，用于把采集到的点位同步为生产工序状态。</summary>
    private readonly IProductionFlowService _productionFlowService;

    /// <summary>当前是否已连接 PLC。</summary>
    private bool _isConnected;

    /// <summary>连接状态提示文字。</summary>
    private string _connectionMessage = "PLC is not connected yet.";

    /// <summary>状态栏提示文字。</summary>
    private string _statusMessage = "Connect the PLC to verify addresses, types and ranges point by point.";

    /// <summary>
    /// 创建 ViewModel、准备点位监视列表并注册命令。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="productionFlowService">工序状态服务。</param>
    public CommunicationDiagnosticsViewModel(
        IPlcService plcService,
        IMachineStateService machineStateService,
        IProductionFlowService productionFlowService)
    {
        _plcService = plcService;
        _machineStateService = machineStateService;
        _productionFlowService = productionFlowService;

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

    /// <summary>PLC 的 IP 地址（只读展示）。</summary>
    public string Ip { get; }

    /// <summary>PLC 的 CPU 型号（只读展示）。</summary>
    public string CpuType { get; }

    /// <summary>PLC 的机架号（只读展示）。</summary>
    public short Rack { get; }

    /// <summary>PLC 的槽位号（只读展示）。</summary>
    public short Slot { get; }

    /// <summary>采集周期（毫秒，只读展示）。</summary>
    public int PollIntervalMs { get; }

    /// <summary>连接参数的汇总文字。</summary>
    public string ConnectionText =>
        $"IP: {Ip}   CPU: {CpuType}   Rack/Slot: {Rack}/{Slot}   Poll interval: {PollIntervalMs} ms";

    /// <summary>当前是否已连接 PLC。</summary>
    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    /// <summary>连接状态提示文字。</summary>
    public string ConnectionMessage
    {
        get => _connectionMessage;
        private set => SetProperty(ref _connectionMessage, value);
    }

    /// <summary>状态栏提示文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>点位监视项集合，供表格绑定。</summary>
    public ObservableCollection<TagMonitorItem> Tags { get; }

    /// <summary>连接 PLC 的命令。</summary>
    public AsyncDelegateCommand ConnectCommand { get; }

    /// <summary>断开 PLC 的命令。</summary>
    public DelegateCommand DisconnectCommand { get; }

    /// <summary>启动周期采集的命令。</summary>
    public DelegateCommand StartPollingCommand { get; }

    /// <summary>停止周期采集的命令。</summary>
    public DelegateCommand StopPollingCommand { get; }

    /// <summary>立即刷新一次点位值的命令。</summary>
    public AsyncDelegateCommand RefreshCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _plcService.TagsUpdated -= OnTagsUpdated;
    }

    /// <summary>连接 PLC 并自动启动周期采集。</summary>
    private async Task ConnectAsync()
    {
        try
        {
            StatusMessage = "Connecting to PLC...";
            await _plcService.ConnectAsync();
            _plcService.StartPolling();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Connection failed: {ex.Message}";
        }
    }

    /// <summary>断开 PLC 连接。</summary>
    private void Disconnect()
    {
        _plcService.Disconnect();
        StatusMessage = "PLC disconnected.";
    }

    /// <summary>启动周期采集。</summary>
    private void StartPolling()
    {
        _plcService.StartPolling();
        StatusMessage = $"Cyclic polling started; interval {PollIntervalMs} ms.";
    }

    /// <summary>停止周期采集。</summary>
    private void StopPolling()
    {
        _plcService.StopPolling();
        StatusMessage = "Cyclic polling stopped.";
    }

    /// <summary>立即读取一次全部点位并刷新显示。</summary>
    private async Task RefreshAsync()
    {
        try
        {
            var readings = await _plcService.ReadBatchAsync(_plcService.Tags);
            ApplyReadings(readings);
            StatusMessage = $"Refreshed {readings.Count} points.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Refresh failed: {ex.Message}";
        }
    }

    /// <summary>
    /// 连接状态变化回调：同步界面显示并更新设备状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">连接状态事件参数。</param>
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

    /// <summary>
    /// 采集完成回调：把最新读数刷新到界面。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="readings">本次采集到的点位读数。</param>
    private void OnTagsUpdated(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        Application.Current.Dispatcher.Invoke(() => ApplyReadings(readings));
    }

    /// <summary>
    /// 把点位读数写入监视列表，并同步到设备状态服务。
    /// </summary>
    /// <param name="readings">点位读数集合。</param>
    private void ApplyReadings(IReadOnlyList<PlcTagReadResult> readings)
    {
        foreach (var reading in readings)
        {
            var item = Tags.FirstOrDefault(tag => tag.Name == reading.Name);
            item?.Update(reading);
        }

        _machineStateService.UpdateFromTags(readings);
        _productionFlowService.UpdateFromTags(readings);
    }

    /// <summary>刷新各命令的可用状态。</summary>
    private void RaiseCommands()
    {
        ConnectCommand.RaiseCanExecuteChanged();
        DisconnectCommand.RaiseCanExecuteChanged();
        StartPollingCommand.RaiseCanExecuteChanged();
        StopPollingCommand.RaiseCanExecuteChanged();
        RefreshCommand.RaiseCanExecuteChanged();
    }
}
