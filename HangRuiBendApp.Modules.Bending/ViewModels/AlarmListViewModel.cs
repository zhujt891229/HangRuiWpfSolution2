using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class AlarmListViewModel : BindableBase, IDestructible
{
    private readonly IAlarmService _alarmService;
    private string _currentAlarmText = "当前无活动报警。";
    private int _activeCount;

    public AlarmListViewModel(IAlarmService alarmService)
    {
        _alarmService = alarmService;
        History = new ObservableCollection<AlarmRecord>(_alarmService.History);

        AcknowledgeAllCommand = new DelegateCommand(AcknowledgeAll, () => _alarmService.ActiveAlarms.Count > 0);
        ClearHistoryCommand = new DelegateCommand(ClearHistory, () => _alarmService.History.Any(alarm => !alarm.IsActive));

        _alarmService.Changed += OnAlarmsChanged;
        Refresh();
    }

    public ObservableCollection<AlarmRecord> History { get; }

    public string CurrentAlarmText
    {
        get => _currentAlarmText;
        private set => SetProperty(ref _currentAlarmText, value);
    }

    public int ActiveCount
    {
        get => _activeCount;
        private set => SetProperty(ref _activeCount, value);
    }

    public string ActiveCountText => $"当前活动报警数：{ActiveCount}";

    public DelegateCommand AcknowledgeAllCommand { get; }

    public DelegateCommand ClearHistoryCommand { get; }

    public void Destroy()
    {
        _alarmService.Changed -= OnAlarmsChanged;
    }

    private void AcknowledgeAll()
    {
        _alarmService.AcknowledgeAllActive();
    }

    private void ClearHistory()
    {
        _alarmService.ClearHistory();
    }

    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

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
