using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 日志管理 ViewModel：直接从 SQLite 分页查询并筛选操作日志。
/// 管理员和工程师可查看。
/// </summary>
public sealed class LogManagementViewModel : PagedViewModelBase, IDestructible
{
    private readonly ILocalDatabase _database;
    private readonly IOperationLogService _operationLogService;
    private readonly IAuthService _authService;

    private string _keyword = string.Empty;
    private string _selectedLevel = "All";
    private string _statusMessage = "Showing recent operation logs.";

    /// <summary>
    /// 创建日志管理 ViewModel。
    /// </summary>
    /// <param name="database">本地数据库服务，用于分页查询操作日志。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="tipsService">轻量提示服务。</param>
    public LogManagementViewModel(
        ILocalDatabase database,
        IOperationLogService operationLogService,
        IAuthService authService,
        ITipsService tipsService)
        : base(tipsService)
    {
        _database = database;
        _operationLogService = operationLogService;
        _authService = authService;

        LevelOptions = new[] { "All", "Info", "Warning", "Error" };
        Logs = new ObservableCollection<OperationLogEntry>();

        RefreshCommand = new DelegateCommand(RefreshLogs);

        _operationLogService.Changed += OnOperationLogsChanged;
        _authService.AuthChanged += OnAuthChanged;

        ApplyFilter();
    }

    /// <summary>当前页显示的日志条目。</summary>
    public ObservableCollection<OperationLogEntry> Logs { get; }

    /// <summary>可选日志级别。</summary>
    public IReadOnlyList<string> LevelOptions { get; }

    /// <summary>关键字筛选。</summary>
    public string Keyword
    {
        get => _keyword;
        set
        {
            if (SetProperty(ref _keyword, value))
            {
                ResetToFirstPage();
                ApplyFilter();
            }
        }
    }

    /// <summary>当前选中的日志级别。</summary>
    public string SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            if (SetProperty(ref _selectedLevel, value))
            {
                ResetToFirstPage();
                ApplyFilter();
            }
        }
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>当前账号是否有日志查看权限。</summary>
    public bool CanViewLogs => PermissionPolicy.CanViewLogs(_authService.CurrentUser?.Role);

    /// <summary>刷新日志命令。</summary>
    public DelegateCommand RefreshCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _operationLogService.Changed -= OnOperationLogsChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>查询成功后的提示内容。</summary>
    protected override string? QueryTipMessage => StatusMessage;

    /// <inheritdoc />
    protected override void SetQueryErrorStatus(string message) => StatusMessage = message;

    private void RefreshLogs()
    {
        try
        {
            ApplyFilter();
            ShowQueryTip();
        }
        catch (Exception ex)
        {
            SetQueryErrorStatus(ShowQueryError(ex));
        }
    }

    private void ApplyFilter()
    {
        var keyword = Keyword.Trim();
        var levels = BuildLevelCandidates(SelectedLevel);
        var total = _database.CountLogs(keyword, levels);

        SetPagedQuery(
            total,
            (pageIndex, pageSize) => _database.QueryLogs(keyword, levels, pageIndex, pageSize)
                .Select(ToEntry)
                .ToList(),
            Logs);

        StatusMessage = $"{FilteredCount} log entries.";
    }

    /// <summary>把中文级别筛选项映射为落库英文级别；“全部”返回 null。</summary>
    private static string? NormalizeLevel(string level) => level switch
    {
        "All" or "All" => null,
        "Info" or "Info" => "Info",
        "Warning" or "Warning" => "Warning",
        "Error" or "Error" => "Error",
        _ => null
    };

    /// <summary>构建级别候选集合，同时兼容英文新日志与历史中文日志。</summary>
    private static IReadOnlyList<string>? BuildLevelCandidates(string selectedLevel)
    {
        var normalized = NormalizeLevel(selectedLevel);
        if (normalized is null)
        {
            return null;
        }

        return string.Equals(normalized, selectedLevel, StringComparison.OrdinalIgnoreCase)
            ? new[] { normalized }
            : new[] { normalized, selectedLevel };
    }

    private static OperationLogEntry ToEntry(OperationLogEntity entity) => new()
    {
        Timestamp = entity.Timestamp,
        Level = entity.Level,
        User = entity.User,
        Category = entity.Category,
        Message = entity.Message
    };

    private void OnOperationLogsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(ApplyFilter);
    }

    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() => RaisePropertyChanged(nameof(CanViewLogs)));
    }
}
