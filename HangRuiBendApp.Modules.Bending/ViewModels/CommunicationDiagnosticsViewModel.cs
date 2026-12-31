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
/// 通信诊断 ViewModel：管理 PLC 连接、周期采集，并以页签形式提供点位诊断、轴状态与分系统监控。
/// </summary>
public sealed class CommunicationDiagnosticsViewModel : BindableBase, IDestructible
{
    /// <summary>PLC 通信服务。</summary>
    private readonly IPlcService _plcService;

    /// <summary>设备状态服务，用于把采集到的点位同步为设备状态。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>工序状态服务，用于把采集到的点位同步为生产工序状态。</summary>
    private readonly IProductionFlowService _productionFlowService;

    /// <summary>全量点位资产库。</summary>
    private readonly ITagLibraryService _tagLibrary;

    /// <summary>当前是否已连接 PLC。</summary>
    private bool _isConnected;

    /// <summary>当前页签索引：0 点位诊断、1 轴状态、2 分系统监控。</summary>
    private int _selectedTabIndex;

    /// <summary>连接状态提示文字。</summary>
    private string _connectionMessage = "PLC is not connected yet.";

    /// <summary>状态栏提示文字。</summary>
    private string _statusMessage = "Connect the PLC to verify addresses, types and ranges point by point.";

    /// <summary>当前选中的分系统。</summary>
    private SubsystemDefinition? _selectedSubsystem;

    /// <summary>
    /// 创建 ViewModel、准备点位监视列表并注册命令。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="productionFlowService">工序状态服务。</param>
    /// <param name="tagLibrary">全量点位资产库。</param>
    public CommunicationDiagnosticsViewModel(
        IPlcService plcService,
        IMachineStateService machineStateService,
        IProductionFlowService productionFlowService,
        ITagLibraryService tagLibrary)
    {
        _plcService = plcService;
        _machineStateService = machineStateService;
        _productionFlowService = productionFlowService;
        _tagLibrary = tagLibrary;

        var settings = _plcService.Settings;
        Ip = settings.Ip;
        CpuType = settings.CpuType;
        Rack = settings.Rack;
        Slot = settings.Slot;
        PollIntervalMs = settings.PollIntervalMs;

        Tags = new ObservableCollection<TagMonitorItem>(
            _plcService.Tags.Select(tag => new TagMonitorItem(tag)));
        AxisItems = new ObservableCollection<TagValueItem>();
        AxisSubsystems = new List<SubsystemDefinition>
        {
            new("Feeding System", "Feeding cylinders, XYB cylinders and lateral transfer mechanism", new[]
            {
                "Feeding Cylinder Control", "XYB Cylinder", "Left/Right Transfer"
            }),
            new("Bending System", "Bending values, half-bend support, speed/position, booster axis and operation signals", new[]
            {
                "Bending Values", "Bender Half-bend Support Manual Control Feedback", "Bender Speed & Position",
                "Bender Home Settings", "Booster Axis", "Bend Servo Manual Control Feedback", "Enable", "Operation Signals"
            }),
            new("Measuring System", "Measuring cylinders, measuring servo feedback and encoders", new[]
            {
                "Measuring Cylinder Control", "Measuring Feedback", "Measuring Servo Manual Control Feedback", "Encoder"
            }),
            new("Platform System", "Fixed platform, lifting platforms, V-positioning and roller table", new[]
            {
                "Fixed Platform", "Large Lift Platform", "Large Lift Platform Servo", "Small Lift Platform", "V-positioning Servo", "Roller Table"
            })
        };
        SubsystemItems = new ObservableCollection<TagValueItem>();
        BuildAxisItems();
        _selectedSubsystem = AxisSubsystems.FirstOrDefault();
        BuildSubsystemItems();

        ConnectCommand = new AsyncDelegateCommand(ConnectAsync, () => !_plcService.IsConnected);
        DisconnectCommand = new DelegateCommand(Disconnect, () => _plcService.IsConnected);
        StartPollingCommand = new DelegateCommand(StartPolling, () => _plcService.IsConnected);
        StopPollingCommand = new DelegateCommand(StopPolling);
        RefreshCommand = new AsyncDelegateCommand(RefreshAsync, () => _plcService.IsConnected);
        RefreshSubsystemCommand = new DelegateCommand(RefreshSubsystem);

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

    /// <summary>当前页签索引：0 点位诊断、1 轴状态、2 分系统监控。</summary>
    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (SetProperty(ref _selectedTabIndex, value))
            {
                ApplySubscriptions();
            }
        }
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

    /// <summary>点位诊断页的点位监视项集合。</summary>
    public ObservableCollection<TagMonitorItem> Tags { get; }

    /// <summary>轴状态页的关键伺服轴点位集合。</summary>
    public ObservableCollection<TagValueItem> AxisItems { get; }

    /// <summary>可选分系统列表。</summary>
    public IReadOnlyList<SubsystemDefinition> AxisSubsystems { get; }

    /// <summary>当前选中分系统。</summary>
    public SubsystemDefinition? SelectedSubsystem
    {
        get => _selectedSubsystem;
        set
        {
            if (SetProperty(ref _selectedSubsystem, value))
            {
                BuildSubsystemItems();
                if (_selectedTabIndex == 2)
                {
                    ApplySubscriptions();
                }

                StatusMessage = _selectedSubsystem is null
                    ? "Please select a subsystem."
                    : $"{_selectedSubsystem.Name}: {_selectedSubsystem.Description}, {SubsystemItems.Count} points in total.";
            }
        }
    }

    /// <summary>当前分系统的点位列表。</summary>
    public ObservableCollection<TagValueItem> SubsystemItems { get; }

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

    /// <summary>手动刷新当前分系统点位值的命令。</summary>
    public DelegateCommand RefreshSubsystemCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _plcService.TagsUpdated -= OnTagsUpdated;
        _plcService.ClearSubscriptions();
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

    /// <summary>手动读取当前分系统的全部点位。</summary>
    private async void RefreshSubsystem()
    {
        if (SelectedSubsystem is null || !_plcService.IsConnected)
        {
            StatusMessage = "PLC is disconnected or no subsystem is selected.";
            return;
        }

        try
        {
            var readings = await _plcService.ReadGroupsAsync(SelectedSubsystem.Groups);
            ApplyReadings(readings);
            StatusMessage = $"{SelectedSubsystem.Name} refreshed {readings.Count} points.";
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
    /// 采集完成回调：把最新读数刷新到当前页签并同步设备状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="readings">本次采集到的点位读数。</param>
    private void OnTagsUpdated(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        Application.Current.Dispatcher.Invoke(() => ApplyReadings(readings));
    }

    /// <summary>
    /// 把点位读数写入三个页签的监视列表，并同步到设备状态服务。
    /// </summary>
    /// <param name="readings">点位读数集合。</param>
    private void ApplyReadings(IReadOnlyList<PlcTagReadResult> readings)
    {
        foreach (var reading in readings)
        {
            var tag = Tags.FirstOrDefault(item => item.Name == reading.Name);
            tag?.Update(reading);
            ApplyTagValue(AxisItems, reading);
            ApplyTagValue(SubsystemItems, reading);
        }

        _machineStateService.UpdateFromTags(readings);
        _productionFlowService.UpdateFromTags(readings);
    }

    /// <summary>把单条读数写入实时值显示项集合。</summary>
    /// <param name="items">目标集合。</param>
    /// <param name="reading">点位读数。</param>
    private static void ApplyTagValue(ObservableCollection<TagValueItem> items, PlcTagReadResult reading)
    {
        var item = items.FirstOrDefault(t => string.Equals(t.Name, reading.Name, StringComparison.OrdinalIgnoreCase));
        if (item is null)
        {
            return;
        }

        item.Value = reading.EngineeringValue.HasValue
            ? $"{reading.EngineeringValue.Value:F3} {reading.Unit}".Trim()
            : reading.RawValue?.ToString() ?? "--";
        item.UpdatedAt = reading.Timestamp;
        item.IsChanged = reading.IsChanged;
    }

    /// <summary>按当前页签设置 PLC 订阅分组（统一单一入口，避免多页签相互覆盖）。</summary>
    private void ApplySubscriptions()
    {
        _plcService.ClearSubscriptions();
        switch (_selectedTabIndex)
        {
            case 1:
                var groups = AxisItems
                    .Select(item => item.Group)
                    .Where(group => !string.IsNullOrWhiteSpace(group))
                    .Distinct()
                    .ToList();
                _plcService.SubscribeGroups(groups);
                StatusMessage = $"Axis Status: {AxisItems.Count} points in {groups.Count} groups.";
                break;

            case 2:
                if (SelectedSubsystem is not null)
                {
                    _plcService.SubscribeGroups(SelectedSubsystem.Groups);
                    StatusMessage = $"{SelectedSubsystem.Name}: {SelectedSubsystem.Description}, {SubsystemItems.Count} points in total.";
                }
                else
                {
                    StatusMessage = "Please select a subsystem.";
                }
                break;

            default:
                StatusMessage = "Connect the PLC to verify addresses, types and ranges point by point.";
                break;
        }
    }

    /// <summary>构建轴状态页的关键伺服轴点位列表。</summary>
    private void BuildAxisItems()
    {
        AxisItems.Clear();
        foreach (var name in AxisTagNames)
        {
            var tag = _tagLibrary.Find(name);
            if (tag is null)
            {
                continue;
            }

            AxisItems.Add(new TagValueItem
            {
                Name = tag.Name,
                Description = tag.Description,
                Address = tag.Address,
                Group = tag.Group,
                DataType = tag.DataType.ToString(),
                Access = tag.Access.ToString(),
                Unit = tag.Unit
            });
        }
    }

    /// <summary>按当前分系统包含的组构建点位列表。</summary>
    private void BuildSubsystemItems()
    {
        SubsystemItems.Clear();
        if (SelectedSubsystem is null)
        {
            return;
        }

        foreach (var group in SelectedSubsystem.Groups)
        {
            foreach (var tag in _tagLibrary.GetTagsByGroup(group))
            {
                SubsystemItems.Add(new TagValueItem
                {
                    Name = tag.Name,
                    Description = tag.Description,
                    Address = tag.Address,
                    Group = tag.Group,
                    DataType = tag.DataType.ToString(),
                    Access = tag.Access.ToString(),
                    Unit = tag.Unit
                });
            }
        }
    }

    /// <summary>刷新各命令的可用状态。</summary>
    private void RaiseCommands()
    {
        ConnectCommand.RaiseCanExecuteChanged();
        DisconnectCommand.RaiseCanExecuteChanged();
        StartPollingCommand.RaiseCanExecuteChanged();
        StopPollingCommand.RaiseCanExecuteChanged();
        RefreshCommand.RaiseCanExecuteChanged();
        RefreshSubsystemCommand.RaiseCanExecuteChanged();
    }

    /// <summary>轴状态关注的关键点位名称。</summary>
    private static readonly string[] AxisTagNames =
    {
        "Bending Axis Current Position Feedback",
        "Bending Axis Speed Feedback",
        "Bending Axis Enabled Signal",
        "Bending Axis JOP+",
        "Bending Axis JOP-",
        "X-axis Current Position Feedback",
        "X-axis Speed Feedback",
        "X-axis Enabled Signal",
        "Y-axis Current Position Feedback",
        "Y-axis Speed Feedback",
        "Y-axis Enabled Signal",
        "Half-bend Support JOP+",
        "Half-bend Support JOP-",
        "Feeding 1 Current Position Feedback",
        "Feeding 2 Current Position Feedback",
        "Master Home",
        "Push Bender Home"
    };

    /// <summary>分系统定义。</summary>
    /// <param name="Name">分系统名称。</param>
    /// <param name="Description">包含的机构说明。</param>
    /// <param name="Groups">对应的 WinCC 点位分组。</param>
    public sealed record SubsystemDefinition(string Name, string Description, IReadOnlyList<string> Groups);
}
