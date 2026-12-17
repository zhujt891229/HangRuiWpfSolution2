using System.Collections.ObjectModel;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 报表中心 ViewModel：按时间范围导出报警报表与历史数据报表。
/// </summary>
public sealed class ReportCenterViewModel : BindableBase
{
    /// <summary>报表服务。</summary>
    private readonly IReportService _reportService;

    /// <summary>认证服务，用于校验报表权限。</summary>
    private readonly IAuthService _authService;

    /// <summary>操作日志服务。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>报表起始时间。</summary>
    private DateTime _from;

    /// <summary>报表结束时间。</summary>
    private DateTime _to;

    /// <summary>报警级别筛选。</summary>
    private AlarmLevel? _selectedLevel;

    /// <summary>状态提示。</summary>
    private string _statusMessage = "选择时间范围后导出报表。";

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="reportService">报表服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    public ReportCenterViewModel(
        IReportService reportService,
        IAuthService authService,
        IOperationLogService operationLogService)
    {
        _reportService = reportService;
        _authService = authService;
        _operationLogService = operationLogService;

        _from = DateTime.Today;
        _to = DateTime.Now;
        Results = new ObservableCollection<ReportExportResult>();
        LevelOptions = new List<LevelOption>
        {
            new("全部级别", null),
            new("提示", AlarmLevel.Info),
            new("警告", AlarmLevel.Warning),
            new("故障", AlarmLevel.Fault)
        };

        ExportAlarmCommand = new DelegateCommand(ExportAlarm);
        ExportHistoryCommand = new DelegateCommand(ExportHistory);
    }

    /// <summary>报表起始时间。</summary>
    public DateTime From
    {
        get => _from;
        set => SetProperty(ref _from, value);
    }

    /// <summary>报表结束时间。</summary>
    public DateTime To
    {
        get => _to;
        set => SetProperty(ref _to, value);
    }

    /// <summary>级别筛选项。</summary>
    public IReadOnlyList<LevelOption> LevelOptions { get; }

    /// <summary>当前选中的级别筛选值。</summary>
    public AlarmLevel? SelectedLevel
    {
        get => _selectedLevel;
        set => SetProperty(ref _selectedLevel, value);
    }

    /// <summary>最近生成的报表记录。</summary>
    public ObservableCollection<ReportExportResult> Results { get; }

    /// <summary>报表输出目录。</summary>
    public string ReportDirectory => _reportService.ReportDirectory;

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>导出报警报表命令。</summary>
    public DelegateCommand ExportAlarmCommand { get; }

    /// <summary>导出历史数据报表命令。</summary>
    public DelegateCommand ExportHistoryCommand { get; }

    /// <summary>当前账号是否有报表权限。</summary>
    private bool CanExport() =>
        _authService.HasPermission(Permission.ViewReport) || _authService.HasPermission(Permission.ViewHistory);

    /// <summary>导出报警报表。</summary>
    private void ExportAlarm()
    {
        if (!ValidateRange() || !EnsurePermission())
        {
            return;
        }

        var result = _reportService.ExportAlarmReport(From, To, SelectedLevel);
        AddResult(result, "报警报表");
    }

    /// <summary>导出历史数据报表。</summary>
    private void ExportHistory()
    {
        if (!ValidateRange() || !EnsurePermission())
        {
            return;
        }

        var result = _reportService.ExportHistoryReport(From, To);
        AddResult(result, "历史数据报表");
    }

    /// <summary>校验时间范围。</summary>
    private bool ValidateRange()
    {
        if (From > To)
        {
            StatusMessage = "导出失败：起始时间不能晚于结束时间。";
            return false;
        }

        return true;
    }

    /// <summary>校验报表权限。</summary>
    private bool EnsurePermission()
    {
        if (CanExport())
        {
            return true;
        }

        StatusMessage = "导出失败：当前账号没有报表导出权限。";
        return false;
    }

    /// <summary>记录导出结果并更新提示。</summary>
    /// <param name="result">导出结果。</param>
    /// <param name="title">报表类型名称。</param>
    private void AddResult(ReportExportResult result, string title)
    {
        Results.Insert(0, result);
        StatusMessage = $"{title}：{result.Summary} 文件：{result.FilePath}";
        _operationLogService.Log("报表", $"{title}导出，{result.RowCount} 行。");
        ExportAlarmCommand.RaiseCanExecuteChanged();
        ExportHistoryCommand.RaiseCanExecuteChanged();
    }

    /// <summary>报警级别筛选项。</summary>
    /// <param name="Name">显示名称。</param>
    /// <param name="Value">对应级别值；为空表示全部。</param>
    public sealed record LevelOption(string Name, AlarmLevel? Value);
}
