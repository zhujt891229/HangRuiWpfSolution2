using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 报表中心 ViewModel：导出报警、历史与工序阶段报表，并支持目录打开与过期清理。
/// </summary>
public sealed class ReportCenterViewModel : BindableBase
{
    /// <summary>报表服务。</summary>
    private readonly IReportService _reportService;

    /// <summary>认证服务，用于校验报表权限。</summary>
    private readonly IAuthService _authService;

    /// <summary>工序状态服务，用于导出阶段耗时报表。</summary>
    private readonly IProductionFlowService _productionFlowService;

    /// <summary>操作日志服务。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>轻量提示服务。</summary>
    private readonly ITipsService _tipsService;

    /// <summary>报表起始时间。</summary>
    private DateTime _from;

    /// <summary>报表结束时间。</summary>
    private DateTime _to;

    /// <summary>报警级别筛选。</summary>
    private AlarmLevel? _selectedLevel;

    /// <summary>报表保留天数。</summary>
    private int _reportRetentionDays = 30;

    /// <summary>状态提示。</summary>
    private string _statusMessage = "Select a time range and export the report.";

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="reportService">报表服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="productionFlowService">工序状态服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="tipsService">轻量提示服务。</param>
    public ReportCenterViewModel(
        IReportService reportService,
        IAuthService authService,
        IProductionFlowService productionFlowService,
        IOperationLogService operationLogService,
        ITipsService tipsService)
    {
        _reportService = reportService;
        _authService = authService;
        _productionFlowService = productionFlowService;
        _operationLogService = operationLogService;
        _tipsService = tipsService;

        _from = DateTime.Today;
        _to = DateTime.Now;
        Results = new ObservableCollection<ReportExportResult>();
        LevelOptions = new List<LevelOption>
        {
            new("All Levels", null),
            new("Info", AlarmLevel.Info),
            new("Warning", AlarmLevel.Warning),
            new("Fault", AlarmLevel.Fault)
        };

        ExportAlarmCommand = new DelegateCommand(ExportAlarm, CanExport);
        ExportHistoryCommand = new DelegateCommand(ExportHistory, CanExport);
        ExportStageCommand = new DelegateCommand(ExportStage, CanExport);
        OpenReportDirectoryCommand = new DelegateCommand(OpenReportDirectory, CanExport);
        CleanReportsCommand = new DelegateCommand(CleanReports, CanCleanReports);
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

    /// <summary>报表保留天数。</summary>
    public int ReportRetentionDays
    {
        get => _reportRetentionDays;
        set => SetProperty(ref _reportRetentionDays, value);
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

    /// <summary>导出工序阶段报表命令。</summary>
    public DelegateCommand ExportStageCommand { get; }

    /// <summary>打开报表目录命令。</summary>
    public DelegateCommand OpenReportDirectoryCommand { get; }

    /// <summary>清理过期报表命令。</summary>
    public DelegateCommand CleanReportsCommand { get; }

    /// <summary>当前账号是否有报表权限。</summary>
    private bool CanExport() =>
        PermissionPolicy.CanExportReport(_authService.CurrentUser?.Role);

    /// <summary>当前账号是否可清理报表文件。</summary>
    private bool CanCleanReports() =>
        PermissionPolicy.CanManageSettings(_authService.CurrentUser?.Role);

    /// <summary>导出报警报表。</summary>
    private void ExportAlarm()
    {
        if (!ValidateRange() || !EnsurePermission())
        {
            return;
        }

        var result = _reportService.ExportAlarmReport(From, To, SelectedLevel);
        AddResult(result, "AlarmReport");
    }

    /// <summary>导出历史数据报表。</summary>
    private void ExportHistory()
    {
        if (!ValidateRange() || !EnsurePermission())
        {
            return;
        }

        var result = _reportService.ExportHistoryReport(From, To);
        AddResult(result, "History DataReport");
    }

    /// <summary>导出工序阶段报表。</summary>
    private void ExportStage()
    {
        if (!EnsurePermission())
        {
            return;
        }

        var records = _productionFlowService.Current.History;
        if (records.Count == 0)
        {
            StatusMessage = "No production stage records are available to export.";
            return;
        }

        var result = _reportService.ExportProductionStageReport(records);
        AddResult(result, "Stage Report");
    }

    /// <summary>打开报表目录。</summary>
    private void OpenReportDirectory()
    {
        if (!EnsurePermission())
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(ReportDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = ReportDirectory,
                UseShellExecute = true
            });
            StatusMessage = $"Opened report folder: {ReportDirectory}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to open report folder: {ex.Message}";
        }
    }

    /// <summary>清理过期报表。</summary>
    private void CleanReports()
    {
        if (!CanCleanReports())
        {
            StatusMessage = "Clean failed: current account has no report maintenance permission.";
            return;
        }

        if (ReportRetentionDays < 1)
        {
            StatusMessage = "Clean failed: report retention days must be at least 1.";
            return;
        }

        var deleted = _reportService.CleanOldReports(ReportRetentionDays);
        StatusMessage = $"Deleted {deleted} report files older than {ReportRetentionDays} days.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("Report", StatusMessage);
    }

    /// <summary>校验时间范围。</summary>
    private bool ValidateRange()
    {
        if (From > To)
        {
            StatusMessage = "Export failed: start time cannot be later than end time.";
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

        StatusMessage = "Export failed: the current account has no report export permission.";
        return false;
    }

    /// <summary>记录导出结果并更新提示。</summary>
    /// <param name="result">导出结果。</param>
    /// <param name="title">报表类型名称。</param>
    private void AddResult(ReportExportResult result, string title)
    {
        Results.Insert(0, result);
        StatusMessage = $"{title}: {result.Summary} File: {result.FilePath}";
        _tipsService.ShowSuccess($"{title} exported successfully, {result.RowCount} rows.");
        _operationLogService.Log("Report", $"{title} exported, {result.RowCount} rows.");
        RaiseCommands();
    }

    private void RaiseCommands()
    {
        ExportAlarmCommand.RaiseCanExecuteChanged();
        ExportHistoryCommand.RaiseCanExecuteChanged();
        ExportStageCommand.RaiseCanExecuteChanged();
        OpenReportDirectoryCommand.RaiseCanExecuteChanged();
        CleanReportsCommand.RaiseCanExecuteChanged();
    }

    /// <summary>报警级别筛选项。</summary>
    /// <param name="Name">显示名称。</param>
    /// <param name="Value">对应级别值；为空表示全部。</param>
    public sealed record LevelOption(string Name, AlarmLevel? Value);
}
