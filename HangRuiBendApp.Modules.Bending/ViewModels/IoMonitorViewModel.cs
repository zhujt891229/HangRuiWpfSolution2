using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// IO 监控 ViewModel：按 WinCC 分组浏览全量点位，并订阅当前分组实时刷新。
/// </summary>
public sealed class IoMonitorViewModel : BindableBase, IDestructible
{
    private readonly IPlcService _plcService;
    private readonly ITagLibraryService _tagLibrary;
    private string? _selectedGroup;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="tagLibrary">全量点位资产库。</param>
    public IoMonitorViewModel(IPlcService plcService, ITagLibraryService tagLibrary)
    {
        _plcService = plcService;
        _tagLibrary = tagLibrary;

        Groups = new ObservableCollection<TagGroupInfo>(_tagLibrary.Groups);
        Items = new ObservableCollection<TagValueItem>();
        RefreshCommand = new DelegateCommand(Refresh);

        SelectedGroup = Groups.FirstOrDefault()?.Name;

        _plcService.TagsUpdated += OnTagsUpdated;
        _plcService.ConnectionChanged += OnConnectionChanged;
    }

    /// <summary>分组列表。</summary>
    public ObservableCollection<TagGroupInfo> Groups { get; }

    /// <summary>当前分组点位列表。</summary>
    public ObservableCollection<TagValueItem> Items { get; }

    /// <summary>当前选中的分组。</summary>
    public string? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            if (SetProperty(ref _selectedGroup, value))
            {
                SwitchGroup();
            }
        }
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage { get; private set; } = "Please select a group to view points.";

    /// <summary>手动刷新命令。</summary>
    public DelegateCommand RefreshCommand { get; }

    /// <summary>页面销毁时取消订阅。</summary>
    public void Destroy()
    {
        _plcService.TagsUpdated -= OnTagsUpdated;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _plcService.UnsubscribeGroups(_plcService.SubscribedGroups.ToList());
    }

    private void SwitchGroup()
    {
        _plcService.ClearSubscriptions();
        if (!string.IsNullOrWhiteSpace(SelectedGroup))
        {
            _plcService.SubscribeGroups(new[] { SelectedGroup });
        }

        BuildItems();
        StatusMessage = $"{SelectedGroup ?? "None"}: {Items.Count}";
    }

    private void BuildItems()
    {
        Items.Clear();
        if (string.IsNullOrWhiteSpace(SelectedGroup))
        {
            return;
        }

        foreach (var tag in _tagLibrary.GetTagsByGroup(SelectedGroup))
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

    private async void Refresh()
    {
        if (!_plcService.IsConnected || string.IsNullOrWhiteSpace(SelectedGroup))
        {
            StatusMessage = "PLC is disconnected or no group is selected.";
            RaisePropertyChanged(nameof(StatusMessage));
            return;
        }

        try
        {
            var readings = await _plcService.ReadGroupAsync(SelectedGroup);
            ApplyReadings(readings);
            StatusMessage = $"Refreshed {readings.Count} points.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Refresh failed: {ex.Message}";
        }

        RaisePropertyChanged(nameof(StatusMessage));
    }

    private void OnTagsUpdated(object? sender, IReadOnlyList<PlcTagReadResult> readings)
    {
        Application.Current.Dispatcher.Invoke(() => ApplyReadings(readings));
    }

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            StatusMessage = e.Message;
            RaisePropertyChanged(nameof(StatusMessage));
        });
    }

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
}
