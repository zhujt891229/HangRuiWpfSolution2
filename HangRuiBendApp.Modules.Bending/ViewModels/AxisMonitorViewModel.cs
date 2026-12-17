using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 轴状态 ViewModel：从全量点位资产库中挑选关键伺服轴点位，统一显示位置、速度、使能与原点。
/// </summary>
public sealed class AxisMonitorViewModel : BindableBase, IDestructible
{
    /// <summary>轴状态关注的关键点位名称。</summary>
    private static readonly string[] AxisTagNames =
    {
        "弯曲轴当前位置反馈",
        "弯曲轴速度反馈",
        "弯曲轴已使能信号",
        "弯曲轴JOP+",
        "弯曲轴JOP-",
        "X轴_当前位置反馈",
        "X轴_速度反馈",
        "X轴_已使能信号",
        "Y轴_当前位置反馈",
        "Y轴_速度反馈",
        "Y轴_已使能信号",
        "半弯支撑JOP+",
        "半弯支撑JOP-",
        "送料1当前位置反馈",
        "送料2当前位置反馈",
        "总原点",
        "推弯弯管机原点"
    };

    private readonly IPlcService _plcService;
    private readonly ITagLibraryService _tagLibrary;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="tagLibrary">全量点位资产库。</param>
    public AxisMonitorViewModel(IPlcService plcService, ITagLibraryService tagLibrary)
    {
        _plcService = plcService;
        _tagLibrary = tagLibrary;
        Items = new ObservableCollection<TagValueItem>();

        BuildItems();
        SubscribeRelevantGroups();

        _plcService.TagsUpdated += OnTagsUpdated;
        _plcService.ConnectionChanged += OnConnectionChanged;
    }

    /// <summary>轴状态点位列表。</summary>
    public ObservableCollection<TagValueItem> Items { get; }

    /// <summary>状态提示。</summary>
    public string StatusMessage { get; private set; } = "等待 PLC 数据。";

    /// <summary>页面销毁时取消订阅。</summary>
    public void Destroy()
    {
        _plcService.TagsUpdated -= OnTagsUpdated;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _plcService.UnsubscribeGroups(_plcService.SubscribedGroups.ToList());
    }

    private void BuildItems()
    {
        Items.Clear();
        foreach (var name in AxisTagNames)
        {
            var tag = _tagLibrary.Find(name);
            if (tag is null)
            {
                continue;
            }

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

    private void SubscribeRelevantGroups()
    {
        var groups = Items
            .Select(item => item.Group)
            .Where(group => !string.IsNullOrWhiteSpace(group))
            .Distinct()
            .ToList();
        _plcService.ClearSubscriptions();
        _plcService.SubscribeGroups(groups);
    }

    private void OnTagsUpdated(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        Application.Current.Dispatcher.Invoke(() =>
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

            StatusMessage = $"已刷新 {readings.Count} 个点位。";
            RaisePropertyChanged(nameof(StatusMessage));
        });
    }

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            StatusMessage = e.Message;
            RaisePropertyChanged(nameof(StatusMessage));
        });
    }
}
