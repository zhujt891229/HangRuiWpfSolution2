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
    private string _statusMessage = "请选择分系统。";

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
            new("上料系统", "上料气缸、XYB 气缸、左右横移机构", new[]
            {
                "上料气缸控制", "XYB气缸", "左右横移"
            }),
            new("弯曲系统", "弯曲数值、半弯支撑、速度位置、助推轴与操作信号", new[]
            {
                "弯曲数值", "弯管机半弯支撑手动控制反馈", "弯管机速度位置",
                "弯管机原点设定", "助推轴", "弯曲后私服手动控制反馈", "使能", "操作信号"
            }),
            new("测量系统", "测量气缸、测量伺服反馈、编码器", new[]
            {
                "测量气缸控制", "测量反馈", "测量伺服手动控制反馈", "编码器"
            }),
            new("平台系统", "固定平台、大小升降平台、V 型定位与电棍筒", new[]
            {
                "固定平台", "大升降平台", "大升降平台伺服", "小升降平台", "V型定位伺服", "电棍筒"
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
        StatusMessage = $"{SelectedSubsystem.Name}：{SelectedSubsystem.Description}，共 {Items.Count} 个点位。";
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
            StatusMessage = "PLC 未连接或未选择分系统。";
            return;
        }

        try
        {
            var readings = await _plcService.ReadGroupsAsync(SelectedSubsystem.Groups);
            ApplyReadings(readings);
            StatusMessage = $"{SelectedSubsystem.Name} 已刷新 {readings.Count} 个点位。";
        }
        catch (Exception ex)
        {
            StatusMessage = $"刷新失败：{ex.Message}";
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
