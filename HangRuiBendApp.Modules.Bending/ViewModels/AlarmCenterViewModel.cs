using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 报警中心 ViewModel：展示报警统计与历史记录，支持筛选、单条/全部确认，
/// 并按 AlarmAcknowledge / SystemSettings 权限控制操作。
/// </summary>
public sealed class AlarmCenterViewModel : BindableBase, IDestructible
{
    /// <summary>报警服务。</summary>
    private readonly IAlarmService _alarmService;

    /// <summary>认证服务，用于权限控制。</summary>
    private readonly IAuthService _authService;

    /// <summary>操作日志服务。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>当前级别筛选。</summary>
    private AlarmLevel? _selectedLevel;

    /// <summary>查询关键字。</summary>
    private string _keyword = string.Empty;

    /// <summary>当前选中的报警记录。</summary>
    private AlarmRecord? _selectedAlarm;

    /// <summary>报警统计信息。</summary>
    private AlarmStatistics _statistics = new();

    /// <summary>状态提示。</summary>
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="alarmService">报警服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    public AlarmCenterViewModel(
        IAlarmService alarmService,
        IAuthService authService,
        IOperationLogService operationLogService)
    {
        _alarmService = alarmService;
        _authService = authService;
        _operationLogService = operationLogService;

        History = new ObservableCollection<AlarmRecord>();
        AcknowledgeSelectedCommand = new DelegateCommand(AcknowledgeSelected, CanAcknowledgeSelected);
        AcknowledgeAllCommand = new DelegateCommand(AcknowledgeAll, CanAcknowledgeAll);
        ClearHistoryCommand = new DelegateCommand(ClearHistory, CanClearHistory);
        SearchCommand = new DelegateCommand(Refresh);

        _alarmService.Changed += OnAlarmsChanged;
        _authService.AuthChanged += OnAuthChanged;
        Refresh();
    }

    /// <summary>报警记录列表。</summary>
    public ObservableCollection<AlarmRecord> History { get; }

    /// <summary>报警级别筛选项。</summary>
    public IReadOnlyList<AlarmLevel?> Levels { get; } = new AlarmLevel?[] { null, AlarmLevel.Info, AlarmLevel.Warning, AlarmLevel.Fault };

    /// <summary>当前级别筛选。</summary>
    public AlarmLevel? SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            if (SetProperty(ref _selectedLevel, value))
            {
                Refresh();
            }
        }
    }

    /// <summary>查询关键字（匹配代码、内容或区域）。</summary>
    public string Keyword
    {
        get => _keyword;
        set => SetProperty(ref _keyword, value);
    }

    /// <summary>当前选中的报警记录。</summary>
    public AlarmRecord? SelectedAlarm
    {
        get => _selectedAlarm;
        set
        {
            if (SetProperty(ref _selectedAlarm, value))
            {
                AcknowledgeSelectedCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>报警统计信息。</summary>
    public AlarmStatistics Statistics
    {
        get => _statistics;
        private set => SetProperty(ref _statistics, value);
    }

    /// <summary>活动报警数量。</summary>
    public int ActiveCount => _alarmService.ActiveAlarms.Count;

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>确认选中报警命令。</summary>
    public DelegateCommand AcknowledgeSelectedCommand { get; }

    /// <summary>确认全部活动报警命令。</summary>
    public DelegateCommand AcknowledgeAllCommand { get; }

    /// <summary>清理已恢复历史命令（仅清内存缓存）。</summary>
    public DelegateCommand ClearHistoryCommand { get; }

    /// <summary>按筛选条件查询命令。</summary>
    public DelegateCommand SearchCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _alarmService.Changed -= OnAlarmsChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>确认当前选中的未确认报警。</summary>
    private void AcknowledgeSelected()
    {
        if (SelectedAlarm is null)
        {
            return;
        }

        _alarmService.Acknowledge(SelectedAlarm.Id);
        _operationLogService.Log("报警", $"确认报警 {SelectedAlarm.Code}：{SelectedAlarm.Message}");
        StatusMessage = $"已确认报警 {SelectedAlarm.Code}。";
    }

    /// <summary>确认全部活动报警。</summary>
    private void AcknowledgeAll()
    {
        _alarmService.AcknowledgeAllActive();
        _operationLogService.Log("报警", "确认全部活动报警。");
        StatusMessage = "已确认全部活动报警。";
    }

    /// <summary>清理内存中的历史记录。</summary>
    private void ClearHistory()
    {
        _alarmService.ClearHistory();
        _operationLogService.Log("报警", "清理已恢复的报警历史缓存。");
    }

    /// <summary>是否允许确认选中报警：需确认权限且选中项未确认。</summary>
    private bool CanAcknowledgeSelected() =>
        _authService.HasPermission(Permission.AlarmAcknowledge)
        && SelectedAlarm is not null
        && SelectedAlarm.AcknowledgedAt is null;

    /// <summary>是否允许确认全部：需确认权限。</summary>
    private bool CanAcknowledgeAll() =>
        _authService.HasPermission(Permission.AlarmAcknowledge);

    /// <summary>是否允许清理历史：需系统设置或用户管理权限。</summary>
    private bool CanClearHistory() =>
        _authService.HasPermission(Permission.SystemSettings)
        || _authService.HasPermission(Permission.ManageUsers);

    /// <summary>报警变化回调。</summary>
    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

    /// <summary>登录状态变化回调：刷新权限相关按钮状态。</summary>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RaiseCommandStates);
    }

    /// <summary>刷新报警列表与统计。</summary>
    private void Refresh()
    {
        var selectedId = SelectedAlarm?.Id;
        History.Clear();

        var source = string.IsNullOrWhiteSpace(Keyword)
            ? _alarmService.History.AsEnumerable()
            : _alarmService.Query(null, null, SelectedLevel, Keyword);

        if (SelectedLevel.HasValue && string.IsNullOrWhiteSpace(Keyword))
        {
            source = source.Where(alarm => alarm.Level == SelectedLevel.Value);
        }

        foreach (var alarm in source)
        {
            History.Add(alarm);
        }

        SelectedAlarm = History.FirstOrDefault(alarm => alarm.Id == selectedId);
        Statistics = _alarmService.GetStatistics();
        StatusMessage = _authService.HasPermission(Permission.AlarmAcknowledge)
            ? $"活动报警 {Statistics.ActiveCount} 条，历史记录 {History.Count} 条，未确认 {Statistics.UnacknowledgedCount} 条。"
            : $"活动报警 {Statistics.ActiveCount} 条，历史记录 {History.Count} 条（当前账号只读）。";
        RaisePropertyChanged(nameof(ActiveCount));
        RaiseCommandStates();
    }

    /// <summary>刷新命令可用状态。</summary>
    private void RaiseCommandStates()
    {
        AcknowledgeSelectedCommand.RaiseCanExecuteChanged();
        AcknowledgeAllCommand.RaiseCanExecuteChanged();
        ClearHistoryCommand.RaiseCanExecuteChanged();
    }
}
