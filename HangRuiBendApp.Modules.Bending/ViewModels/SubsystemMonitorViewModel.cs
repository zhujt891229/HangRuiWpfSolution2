using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 分系统监控 ViewModel：把 WinCC 真实分组按“上料/弯曲/测量/平台”归类，
/// 切换系统时自动订阅对应点位组并显示实时值。
/// </summary>
public sealed class SubsystemMonitorViewModel : BindableBase, IDestructible
{
    /// <summary>PLC 通信服务。</summary>
    private readonly IPlcService _plcService;

    /// <summary>全量点位资产库。</summary>
    private readonly ITagLibraryService _tagLibrary;

    /// <summary>当前选中的分系统。</summary>
    private SubsystemDefinition? _selectedSubsystem;

    /// <summary>状态提示。</summary>
    private string _statusMessage = "Please select a subsystem.";

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="tagLibrary">全量点位资产库。</param>
    public SubsystemMonitorViewModel(IPlcService plcService, ITagLibraryService tagLibrary)
    {
        _plcService = plcService;
        _tagLibrary = tagLibrary;

        Subsystems = new List<SubsystemDefinition>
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

        Items = new ObservableCollection<TagValueItem>();
        RefreshCommand = new DelegateCommand(Refresh);

        _plcService.TagsUpdated += OnTagsUpdated;
        _plcService.ConnectionChanged += OnConnectionChanged;

        SelectedSubsystem = Subsystems.FirstOrDefault();
    }

    /// <summary>可选分系统列表。</summary>
    public IReadOnlyList<SubsystemDefinition> Subsystems { get; }

    /// <summary>当前选中分系统。</summary>
    public SubsystemDefinition? SelectedSubsystem
    {
        get => _selectedSubsystem;
        set
        {
            if (SetProperty(ref _selectedSubsystem, value))
            {
                SwitchSubsystem();
            }
        }
    }

    /// <summary>当前分系统的点位列表。</summary>
    public ObservableCollection<TagValueItem> Items { get; }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>手动刷新命令。</summary>
    public DelegateCommand RefreshCommand { get; }

    /// <summary>页面销毁时取消订阅并解除事件。</summary>
    public void Destroy()
    {
        _plcService.TagsUpdated -= OnTagsUpdated;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _plcService.ClearSubscriptions();
    }

    /// <summary>切换分系统：更新订阅组并重建点位列表。</summary>
    private void SwitchSubsystem()
    {
        _plcService.ClearSubscriptions();
        if (SelectedSubsystem is null)
        {
            Items.Clear();
            return;
        }

        _plcService.SubscribeGroups(SelectedSubsystem.Groups);
        BuildItems();
        StatusMessage = $"{SelectedSubsystem.Name}: {SelectedSubsystem.Description}, {Items.Count} points in total.";
    }

    /// <summary>按当前分系统包含的组构建点位列表。</summary>
    private void BuildItems()
    {
        Items.Clear();
        if (SelectedSubsystem is null)
        {
            return;
        }

        foreach (var group in SelectedSubsystem.Groups)
        {
            foreach (var tag in _tagLibrary.GetTagsByGroup(group))
            {
                Items.Add(new TagValueItem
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

    /// <summary>手动读取当前分系统的全部点位。</summary>
    private async void Refresh()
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

    /// <summary>轮询更新回调。</summary>
    private void OnTagsUpdated(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        Application.Current.Dispatcher.Invoke(() => ApplyReadings(readings));
    }

    /// <summary>连接状态变化回调。</summary>
    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() => StatusMessage = e.Message);
    }

    /// <summary>把读取结果写入当前显示点位。</summary>
    private void ApplyReadings(IReadOnlyList<PlcTagReadResult> readings)
    {
        foreach (var reading in readings)
        {
            var item = Items.FirstOrDefault(t => string.Equals(t.Name, reading.Name, StringComparison.OrdinalIgnoreCase));
            if (item is null)
            {
                continue;
            }

            item.Value = reading.EngineeringValue.HasValue
                ? $"{reading.EngineeringValue.Value:F3} {reading.Unit}".Trim()
                : reading.RawValue?.ToString() ?? "--";
            item.UpdatedAt = reading.Timestamp;
            item.IsChanged = reading.IsChanged;
        }
    }

    /// <summary>分系统定义。</summary>
    /// <param name="Name">分系统名称。</param>
    /// <param name="Description">包含的机构说明。</param>
    /// <param name="Groups">对应的 WinCC 点位分组。</param>
    public sealed record SubsystemDefinition(string Name, string Description, IReadOnlyList<string> Groups);
}
