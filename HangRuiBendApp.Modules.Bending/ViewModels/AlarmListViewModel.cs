using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 报警列表 ViewModel：展示当前活动报警与历史报警，并提供确认、清除操作。
/// </summary>
public sealed class AlarmListViewModel : BindableBase, IDestructible
{
    /// <summary>报警服务，用于读取报警数据与执行确认、清除操作。</summary>
    private readonly IAlarmService _alarmService;

    /// <summary>当前活动报警的文字描述。</summary>
    private string _currentAlarmText = "当前无活动报警。";

    /// <summary>当前活动报警数量。</summary>
    private int _activeCount;

    /// <summary>
    /// 创建 ViewModel、订阅报警变化并执行首次刷新。
    /// </summary>
    /// <param name="alarmService">报警服务。</param>
    public AlarmListViewModel(IAlarmService alarmService)
    {
        _alarmService = alarmService;
        History = new ObservableCollection<AlarmRecord>(_alarmService.History);

        AcknowledgeAllCommand = new DelegateCommand(AcknowledgeAll, () => _alarmService.ActiveAlarms.Count > 0);
        ClearHistoryCommand = new DelegateCommand(ClearHistory, () => _alarmService.History.Any(alarm => !alarm.IsActive));

        _alarmService.Changed += OnAlarmsChanged;
        Refresh();
    }

    /// <summary>历史报警集合（最新在前），供列表绑定。</summary>
    public ObservableCollection<AlarmRecord> History { get; }

    /// <summary>当前活动报警的文字描述。</summary>
    public string CurrentAlarmText
    {
        get => _currentAlarmText;
        private set => SetProperty(ref _currentAlarmText, value);
    }

    /// <summary>当前活动报警数量。</summary>
    public int ActiveCount
    {
        get => _activeCount;
        private set => SetProperty(ref _activeCount, value);
    }

    /// <summary>活动报警数量的文字描述。</summary>
    public string ActiveCountText => $"当前活动报警数：{ActiveCount}";

    /// <summary>一键确认全部活动报警的命令。</summary>
    public DelegateCommand AcknowledgeAllCommand { get; }

    /// <summary>清除已解除历史记录的命令。</summary>
    public DelegateCommand ClearHistoryCommand { get; }

    /// <summary>页面销毁时解除事件订阅，避免内存泄漏。</summary>
    public void Destroy()
    {
        _alarmService.Changed -= OnAlarmsChanged;
    }

    /// <summary>确认全部活动报警。</summary>
    private void AcknowledgeAll()
    {
        _alarmService.AcknowledgeAllActive();
    }

    /// <summary>清除已解除的历史报警。</summary>
    private void ClearHistory()
    {
        _alarmService.ClearHistory();
    }

    /// <summary>
    /// 报警数据变化回调：切换到 UI 线程刷新界面。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

    /// <summary>刷新报警列表、活动数量与提示文字，并更新命令可用状态。</summary>
    private void Refresh()
    {
        History.Clear();
        foreach (var alarm in _alarmService.History)
        {
            History.Add(alarm);
        }

        ActiveCount = _alarmService.ActiveAlarms.Count;
        RaisePropertyChanged(nameof(ActiveCountText));
        CurrentAlarmText = ActiveCount == 0
            ? "当前无活动报警。"
            : string.Join("；", _alarmService.ActiveAlarms.Select(alarm => $"[{alarm.Code}] {alarm.Message}"));

        AcknowledgeAllCommand.RaiseCanExecuteChanged();
        ClearHistoryCommand.RaiseCanExecuteChanged();
    }
}
