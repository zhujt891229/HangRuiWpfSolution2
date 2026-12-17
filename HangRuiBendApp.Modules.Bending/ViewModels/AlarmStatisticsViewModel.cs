using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Localization;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 报警统计 ViewModel：按时间范围统计报警频次、MTTR、MTBF，
/// 以及按报警代码和设备区域分布。
/// </summary>
public sealed class AlarmStatisticsViewModel : BindableBase, IDestructible
{
    /// <summary>报警服务。</summary>
    private readonly IAlarmService _alarmService;

    /// <summary>当前选择的时间范围。</summary>
    private string _selectedRange = "最近 7 天";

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

    /// <summary>状态提示。</summary>
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="alarmService">报警服务。</param>
    public AlarmStatisticsViewModel(IAlarmService alarmService)
    {
        _alarmService = alarmService;
        ByCode = new ObservableCollection<AlarmFrequencyItem>();
        ByArea = new ObservableCollection<AlarmFrequencyItem>();
        RefreshCommand = new DelegateCommand(Refresh);
        _alarmService.Changed += OnAlarmsChanged;
        Refresh();
    }

    /// <summary>可选时间范围。</summary>
    public IReadOnlyList<string> Ranges { get; } = new[] { "最近 24 小时", "最近 7 天", "最近 30 天", "全部历史" };

    /// <summary>当前时间范围。</summary>
    public string SelectedRange
    {
        get => _selectedRange;
        set
        {
            if (SetProperty(ref _selectedRange, value))
            {
                Refresh();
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

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>按报警代码频次分布。</summary>
    public ObservableCollection<AlarmFrequencyItem> ByCode { get; }

    /// <summary>按设备区域频次分布。</summary>
    public ObservableCollection<AlarmFrequencyItem> ByArea { get; }

    /// <summary>刷新统计命令。</summary>
    public DelegateCommand RefreshCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _alarmService.Changed -= OnAlarmsChanged;
    }

    /// <summary>报警历史变化回调。</summary>
    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

    /// <summary>按当前时间范围重新统计。</summary>
    private void Refresh()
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

        StatusMessage = $"统计范围：{label}（自动跟随报警历史刷新，仅统计历史归档记录）。";
    }

    /// <summary>按报警代码分组构建频次列表。</summary>
    /// <param name="records">时段内报警记录。</param>
    /// <param name="total">时段内记录总数。</param>
    private void BuildByCode(IReadOnlyList<AlarmRecord> records, int total)
    {
        ByCode.Clear();
        var groups = records
            .GroupBy(alarm => string.IsNullOrWhiteSpace(alarm.Code) ? "(无代码)" : alarm.Code)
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
            .GroupBy(alarm => string.IsNullOrWhiteSpace(alarm.Area) ? "未分区" : alarm.Area)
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
            "最近 24 小时" => (now.AddHours(-24), "最近 24 小时"),
            "最近 30 天" => (now.AddDays(-30), "最近 30 天"),
            "全部历史" => (null, "全部历史"),
            _ => (now.AddDays(-7), "最近 7 天")
        };
    }

    /// <summary>把秒数格式化为易读时长。</summary>
    /// <param name="seconds">时长秒数。</param>
    /// <returns>格式化后的时长文字。</returns>
    private static string FormatDuration(double seconds)
    {
        if (seconds < 60)
        {
            return $"{seconds:F1} 秒";
        }

        if (seconds < 3600)
        {
            return $"{seconds / 60:F1} 分钟";
        }

        if (seconds < 86400)
        {
            return $"{seconds / 3600:F1} 小时";
        }

        return $"{seconds / 86400:F1} 天";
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
}
