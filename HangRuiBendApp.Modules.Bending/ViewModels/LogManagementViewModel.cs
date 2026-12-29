using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 日志管理 ViewModel：查看、筛选与清空操作日志。
/// 管理员和工程师可查看；清空日志写入操作审计。
/// </summary>
public sealed class LogManagementViewModel : BindableBase, IDestructible
{
    private readonly IOperationLogService _operationLogService;
    private readonly IAuthService _authService;

    private string _keyword = string.Empty;
    private string _selectedLevel = "All";
    private string _statusMessage = "Showing recent operation logs.";

    /// <summary>
    /// 创建日志管理 ViewModel。
    /// </summary>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="authService">认证服务。</param>
    public LogManagementViewModel(
        IOperationLogService operationLogService,
        IAuthService authService)
    {
        _operationLogService = operationLogService;
        _authService = authService;

        LevelOptions = new[] { "All", "Info", "Warning", "Error" };
        Logs = new ObservableCollection<OperationLogEntry>();

        RefreshCommand = new DelegateCommand(RefreshLogs);
        ClearLogsCommand = new DelegateCommand(ClearLogs, CanClearLogs);

        _operationLogService.Changed += OnOperationLogsChanged;
        _authService.AuthChanged += OnAuthChanged;

        RefreshLogs();
    }

    /// <summary>当前显示的日志条目。</summary>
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

    /// <summary>当前账号是否有清空日志权限（仅管理员）。</summary>
    public bool CanClearLogs() => PermissionPolicy.CanManageSettings(_authService.CurrentUser?.Role);

    /// <summary>刷新日志命令。</summary>
    public DelegateCommand RefreshCommand { get; }

    /// <summary>清空界面日志缓存命令。</summary>
    public DelegateCommand ClearLogsCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _operationLogService.Changed -= OnOperationLogsChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    private void RefreshLogs()
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Logs.Clear();

        var keyword = Keyword.Trim();
        var level = SelectedLevel;
        var count = 0;

        var normalizedLevel = NormalizeLevel(level);
        foreach (var entry in _operationLogService.Entries)
        {
            if (normalizedLevel is not null
                && !string.Equals(entry.Level, normalizedLevel, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(entry.Level, level, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(keyword)
                && !Contains(entry, keyword))
            {
                continue;
            }

            Logs.Add(entry);
            count++;
        }

        StatusMessage = $"{count} log entries.";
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

    private static bool Contains(OperationLogEntry entry, string keyword)
    {
        return entry.Message.Contains(keyword, StringComparison.OrdinalIgnoreCase)
               || entry.User.Contains(keyword, StringComparison.OrdinalIgnoreCase)
               || entry.Category.Contains(keyword, StringComparison.OrdinalIgnoreCase)
               || entry.Level.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private void ClearLogs()
    {
        if (!CanClearLogs())
        {
            StatusMessage = "Operation denied: current account has no permission to clear logs.";
            return;
        }

        _operationLogService.Clear();
        _operationLogService.Log("Log Management", "Cleared the in-memory operation log list.");
        StatusMessage = "UI log cache cleared; log files are unchanged.";
    }

    private void OnOperationLogsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(ApplyFilter);
    }

    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            RaisePropertyChanged(nameof(CanViewLogs));
            ClearLogsCommand.RaiseCanExecuteChanged();
        });
    }
}
