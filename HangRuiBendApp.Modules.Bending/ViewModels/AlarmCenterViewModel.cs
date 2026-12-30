using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 报警中心 ViewModel：合并原报警列表、报警中心、报警统计三页能力，
/// 提供实时活动报警摘要、历史筛选与确认审计，以及时段 KPI、MTTR/MTBF 与频次分布。
/// 按 AlarmAcknowledge / SystemSettings 权限控制操作。
/// </summary>
public sealed class AlarmCenterViewModel : PagedViewModelBase, IDestructible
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

    /// <summary>历史页状态提示。</summary>
    private string _statusMessage = string.Empty;

    /// <summary>当前活动报警的文字摘要。</summary>
    private string _currentAlarmText = "No active alarms.";

    /// <summary>当前活动报警数量。</summary>
    private int _activeCount;

    /// <summary>统计页选择的时间范围。</summary>
    private string _selectedRange = "Last 7 Days";

    /// <summary>时段内报警总数。</summary>
    private int _totalCount;

    /// <summary>时段内故障级报警次数。</summary>
    private int _faultCount;

    /// <summary>时段内未确认报警数。</summary>
    private int _unacknowledgedCount;

    /// <summary>平均恢复时长（MTTR）文字。</summary>
    private string _mttrText = "—";

    /// <summary>平均故障间隔（MTBF 近似）文字。</summary>
    private string _mtbfText = "—";

    /// <summary>统计页状态提示。</summary>
    private string _statisticsStatusMessage = string.Empty;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="alarmService">报警服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="tipsService">轻量提示服务。</param>
    public AlarmCenterViewModel(
        IAlarmService alarmService,
        IAuthService authService,
        IOperationLogService operationLogService,
        ITipsService tipsService)
        : base(tipsService)
    {
        _alarmService = alarmService;
        _authService = authService;
        _operationLogService = operationLogService;

        History = new ObservableCollection<AlarmRecord>();
        ByCode = new ObservableCollection<AlarmFrequencyItem>();
        ByArea = new ObservableCollection<AlarmFrequencyItem>();
        AcknowledgeSelectedCommand = new DelegateCommand(AcknowledgeSelected, CanAcknowledgeSelected);
        AcknowledgeAllCommand = new DelegateCommand(AcknowledgeAll, CanAcknowledgeAll);
        ClearHistoryCommand = new DelegateCommand(ClearHistory, CanClearHistory);
        SearchCommand = new DelegateCommand(Search);
        RefreshStatisticsCommand = new DelegateCommand(RefreshStatistics);

        _alarmService.Changed += OnAlarmsChanged;
        _authService.AuthChanged += OnAuthChanged;
        Refresh();
        RefreshStatistics();
    }

    /// <summary>报警记录列表。</summary>
    public ObservableCollection<AlarmRecord> History { get; }

    /// <summary>报警级别筛选项；默认选中 All（不过滤级别）。</summary>
    public IReadOnlyList<LevelOption> Levels { get; } = new[]
    {
        new LevelOption("All", null),
        new LevelOption("Info", AlarmLevel.Info),
        new LevelOption("Warning", AlarmLevel.Warning),
        new LevelOption("Fault", AlarmLevel.Fault)
    };

    /// <summary>当前级别筛选。</summary>
    public AlarmLevel? SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            if (SetProperty(ref _selectedLevel, value))
            {
                ResetToFirstPage();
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
    public int ActiveCount
    {
        get => _activeCount;
        private set => SetProperty(ref _activeCount, value);
    }

    /// <summary>活动报警数量的文字描述。</summary>
    public string ActiveCountText => $"Current active alarms: {ActiveCount}";

    /// <summary>当前活动报警的文字摘要。</summary>
    public string CurrentAlarmText
    {
        get => _currentAlarmText;
        private set => SetProperty(ref _currentAlarmText, value);
    }

    /// <summary>历史页状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>可选统计时间范围。</summary>
    public IReadOnlyList<string> Ranges { get; } = new[] { "Last 24 Hours", "Last 7 Days", "Last 30 Days", "All History" };

    /// <summary>当前统计时间范围。</summary>
    public string SelectedRange
    {
        get => _selectedRange;
        set
        {
            if (SetProperty(ref _selectedRange, value))
            {
                RefreshStatistics();
            }
        }
    }

    /// <summary>时段内报警总数。</summary>
    public int TotalCount
    {
        get => _totalCount;
        private set => SetProperty(ref _totalCount, value);
    }

    /// <summary>时段内故障级报警次数。</summary>
    public int FaultCount
    {
        get => _faultCount;
        private set => SetProperty(ref _faultCount, value);
    }

    /// <summary>时段内未确认报警数。</summary>
    public int UnacknowledgedCount
    {
        get => _unacknowledgedCount;
        private set => SetProperty(ref _unacknowledgedCount, value);
    }

    /// <summary>平均恢复时长（MTTR）文字。</summary>
    public string MttrText
    {
        get => _mttrText;
        private set => SetProperty(ref _mttrText, value);
    }

    /// <summary>平均故障间隔（MTBF 近似）文字。</summary>
    public string MtbfText
    {
        get => _mtbfText;
        private set => SetProperty(ref _mtbfText, value);
    }

    /// <summary>统计页状态提示。</summary>
    public string StatisticsStatusMessage
    {
        get => _statisticsStatusMessage;
        private set => SetProperty(ref _statisticsStatusMessage, value);
    }

    /// <summary>按报警代码频次分布。</summary>
    public ObservableCollection<AlarmFrequencyItem> ByCode { get; }

    /// <summary>按设备区域频次分布。</summary>
    public ObservableCollection<AlarmFrequencyItem> ByArea { get; }

    /// <summary>确认选中报警命令。</summary>
    public DelegateCommand AcknowledgeSelectedCommand { get; }

    /// <summary>确认全部活动报警命令。</summary>
    public DelegateCommand AcknowledgeAllCommand { get; }

    /// <summary>清理已恢复历史命令（仅清内存缓存）。</summary>
    public DelegateCommand ClearHistoryCommand { get; }

    /// <summary>按筛选条件查询命令。</summary>
    public DelegateCommand SearchCommand { get; }

    /// <summary>刷新统计命令。</summary>
    public DelegateCommand RefreshStatisticsCommand { get; }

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
        _operationLogService.Log("Alarm", $"Acknowledge alarm {SelectedAlarm.Code}: {SelectedAlarm.Message}");
        StatusMessage = $"Alarm {SelectedAlarm.Code} acknowledged.";
    }

    /// <summary>确认全部活动报警。</summary>
    private void AcknowledgeAll()
    {
        _alarmService.AcknowledgeAllActive();
        _operationLogService.Log("Alarm", "Acknowledge all active alarms.");
        StatusMessage = "All active alarms acknowledged.";
    }

    /// <summary>清理已恢复的报警历史（含数据库记录），需二次确认。</summary>
    private void ClearHistory()
    {
        var confirm = LocalizationManager.Translate(
            "Clear all recovered alarm history records from the database? Active alarms will be kept. This operation cannot be undone.");
        if (MessageBox.Show(
                confirm,
                LocalizationManager.Translate("Clear History"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _alarmService.ClearHistory();
        StatusMessage = "Recovered alarm history records cleared from the database.";
        ShowQueryTip();
        _operationLogService.Log("Alarm", StatusMessage);
    }

    /// <summary>是否允许确认选中报警：需确认权限且选中项未确认。</summary>
    private bool CanAcknowledgeSelected() =>
        _authService.HasPermission(Permission.AlarmAcknowledge)
        && SelectedAlarm is not null
        && SelectedAlarm.AcknowledgedAt is null;

    /// <summary>是否允许确认全部：需确认权限且有活动报警。</summary>
    private bool CanAcknowledgeAll() =>
        _authService.HasPermission(Permission.AlarmAcknowledge)
        && _alarmService.ActiveAlarms.Count > 0;

    /// <summary>是否允许清理历史：需系统设置或用户管理权限。</summary>
    private bool CanClearHistory() =>
        PermissionPolicy.CanManageSettings(_authService.CurrentUser?.Role);

    /// <summary>报警变化回调。</summary>
    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Refresh();
            RefreshStatistics();
        });
    }

    /// <summary>登录状态变化回调：刷新权限相关按钮状态。</summary>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RaiseCommandStates);
    }

    /// <summary>查询成功后的提示内容。</summary>
    protected override string? QueryTipMessage => StatusMessage;

    /// <inheritdoc />
    protected override void SetQueryErrorStatus(string message) => StatusMessage = message;

    /// <summary>执行查询并回到第一页。</summary>
    private void Search()
    {
        try
        {
            ResetToFirstPage();
            Refresh();
            ShowQueryTip();
        }
        catch (Exception ex)
        {
            SetQueryErrorStatus(ShowQueryError(ex));
        }
    }

    /// <summary>刷新报警列表、活动摘要与卡片统计。</summary>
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

        SetPageSource(source.ToList(), History);

        SelectedAlarm = History.FirstOrDefault(alarm => alarm.Id == selectedId);
        Statistics = _alarmService.GetStatistics();
        ActiveCount = _alarmService.ActiveAlarms.Count;
        RaisePropertyChanged(nameof(ActiveCountText));
        CurrentAlarmText = ActiveCount == 0
            ? "No active alarms."
            : string.Join("；", _alarmService.ActiveAlarms.Select(alarm => $"[{alarm.Code}] {alarm.Message}"));
        StatusMessage = _authService.HasPermission(Permission.AlarmAcknowledge)
            ? $"{Statistics.ActiveCount} active alarms, {FilteredCount} history records, {Statistics.UnacknowledgedCount} unacknowledged."
            : $"{Statistics.ActiveCount} active alarms, {FilteredCount} history records (read-only account).";
        RaiseCommandStates();
    }

    /// <summary>按当前时间范围重新统计。</summary>
    private void RefreshStatistics()
    {
        var (from, label) = ResolveRange();
        var records = (from.HasValue
                ? _alarmService.Query(from, DateTime.Now, null, null)
                : _alarmService.History)
            .ToList();

        var total = records.Count;
        TotalCount = total;
        FaultCount = records.Count(alarm => alarm.Level == AlarmLevel.Fault);
        UnacknowledgedCount = records.Count(alarm => alarm.AcknowledgedAt is null);

        var cleared = records
            .Where(alarm => alarm.ClearedAt.HasValue && alarm.ClearedAt.Value >= alarm.OccurredAt)
            .ToList();
        MttrText = cleared.Count == 0
            ? "—"
            : FormatDuration(cleared.Average(alarm => (alarm.ClearedAt!.Value - alarm.OccurredAt).TotalSeconds));

        var faults = records
            .Where(alarm => alarm.Level == AlarmLevel.Fault)
            .OrderBy(alarm => alarm.OccurredAt)
            .ToList();
        if (faults.Count >= 2)
        {
            var averageInterval = Enumerable.Range(1, faults.Count - 1)
                .Average(index => (faults[index].OccurredAt - faults[index - 1].OccurredAt).TotalSeconds);
            MtbfText = FormatDuration(averageInterval);
        }
        else
        {
            MtbfText = "—";
        }

        BuildByCode(records, total);
        BuildByArea(records, total);
        StatisticsStatusMessage = $"Statistics range: {label} (auto-refreshed from alarm history archive).";
    }

    /// <summary>按报警代码分组构建频次列表。</summary>
    /// <param name="records">时段内报警记录。</param>
    /// <param name="total">时段内记录总数。</param>
    private void BuildByCode(IReadOnlyList<AlarmRecord> records, int total)
    {
        ByCode.Clear();
        var groups = records
            .GroupBy(alarm => string.IsNullOrWhiteSpace(alarm.Code) ? "((No Code))" : alarm.Code)
            .Select(group =>
            {
                var latest = group.OrderByDescending(alarm => alarm.OccurredAt).First();
                return new
                {
                    Key = group.Key,
                    Count = group.Count(),
                    LatestMessage = latest.Message,
                    LatestTime = latest.OccurredAt
                };
            })
            .OrderByDescending(item => item.Count)
            .ThenByDescending(item => item.LatestTime)
            .Take(15);

        foreach (var item in groups)
        {
            var share = total == 0 ? 0 : item.Count * 100.0 / total;
            ByCode.Add(new AlarmFrequencyItem(
                item.Key,
                item.LatestMessage,
                item.Count,
                share,
                $"{share:F1}%",
                item.LatestTime));
        }
    }

    /// <summary>按设备区域分组构建频次列表。</summary>
    /// <param name="records">时段内报警记录。</param>
    /// <param name="total">时段内记录总数。</param>
    private void BuildByArea(IReadOnlyList<AlarmRecord> records, int total)
    {
        ByArea.Clear();
        var groups = records
            .GroupBy(alarm => string.IsNullOrWhiteSpace(alarm.Area) ? "Unassigned" : alarm.Area)
            .Select(group => new
            {
                Key = group.Key,
                Count = group.Count(),
                LatestTime = group.Max(alarm => alarm.OccurredAt)
            })
            .OrderByDescending(item => item.Count)
            .ThenByDescending(item => item.LatestTime);

        foreach (var item in groups)
        {
            var share = total == 0 ? 0 : item.Count * 100.0 / total;
            ByArea.Add(new AlarmFrequencyItem(
                item.Key,
                string.Empty,
                item.Count,
                share,
                $"{share:F1}%",
                item.LatestTime));
        }
    }

    /// <summary>把当前选择的时间范围解析为起始时间。</summary>
    /// <returns>起始时间（全部历史时为 null）与显示名称。</returns>
    private (DateTime? From, string Label) ResolveRange()
    {
        var now = DateTime.Now;
        return SelectedRange switch
        {
            "Last 24 Hours" => (now.AddHours(-24), "Last 24 Hours"),
            "Last 30 Days" => (now.AddDays(-30), "Last 30 Days"),
            "All History" => (null, "All History"),
            _ => (now.AddDays(-7), "Last 7 Days")
        };
    }

    /// <summary>把秒数格式化为易读时长。</summary>
    /// <param name="seconds">时长秒数。</param>
    /// <returns>格式化后的时长文字。</returns>
    private static string FormatDuration(double seconds)
    {
        if (seconds < 60)
        {
            return $"{seconds:F1} s";
        }

        if (seconds < 3600)
        {
            return $"{seconds / 60:F1} min";
        }

        if (seconds < 86400)
        {
            return $"{seconds / 3600:F1} h";
        }

        return $"{seconds / 86400:F1} d";
    }

    /// <summary>刷新命令可用状态。</summary>
    private void RaiseCommandStates()
    {
        AcknowledgeSelectedCommand.RaiseCanExecuteChanged();
        AcknowledgeAllCommand.RaiseCanExecuteChanged();
        ClearHistoryCommand.RaiseCanExecuteChanged();
    }

    /// <summary>报警频次分布项。</summary>
    /// <param name="Label">代码或区域名称。</param>
    /// <param name="Description">说明文字（如报警内容）。</param>
    /// <param name="Count">发生次数。</param>
    /// <param name="SharePercent">占比百分比，用于进度条。</param>
    /// <param name="ShareText">占比文字。</param>
    /// <param name="LastOccurredAt">最近发生时间。</param>
    public sealed record AlarmFrequencyItem(
        string Label,
        string Description,
        int Count,
        double SharePercent,
        string ShareText,
        DateTime LastOccurredAt)
    {
        /// <summary>返回按当前语言显示的代码或区域名称，便于辅助功能与调试显示。</summary>
        public override string ToString() => LocalizationManager.Translate(Label);
    }

    /// <summary>报警级别筛选项。</summary>
    /// <param name="Name">显示名称。</param>
    /// <param name="Value">对应级别值；为空表示全部。</param>
    public sealed record LevelOption(string Name, AlarmLevel? Value)
    {
        /// <summary>返回按当前语言显示的级别名称。</summary>
        public override string ToString() => LocalizationManager.Translate(Name);
    }
}
