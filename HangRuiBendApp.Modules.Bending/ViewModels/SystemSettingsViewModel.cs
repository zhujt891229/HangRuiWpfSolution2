using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 系统设置 ViewModel：管理 PLC 连接参数、存储目录清理与操作日志查看。
/// </summary>
public sealed class SystemSettingsViewModel : BindableBase, IDestructible
{
    private readonly IPlcService _plcService;
    private readonly ITagLibraryService _tagLibrary;
    private readonly IHistoryService _historyService;
    private readonly IAuthService _authService;
    private readonly IOperationLogService _operationLogService;
    private readonly ISimulationService _simulationService;
    private readonly ILocalizationService _localizationService;

    private LanguageOption? _selectedLanguage;
    private string _ip = string.Empty;
    private int _port = 102;
    private string _cpuType = "S71500";
    private short _rack;
    private short _slot = 1;
    private int _pollIntervalMs = 500;
    private int _readTimeoutMs = 2000;
    private bool _autoReconnect = true;
    private int _purgeDays = 30;
    private string _statusMessage = string.Empty;
    private string _connectionStatus = "未连接";
    private string _currentUserText = "未登录";
    private string _simulationScenario = SimulationService.ScenarioNormal;
    private bool _isSimulationRunning;
    private string _simulationStatus = "离线模拟未运行。";

    /// <summary>
    /// 创建 ViewModel 并加载当前连接参数与存储信息。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="tagLibrary">点位资产库服务。</param>
    /// <param name="historyService">历史数据服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="simulationService">离线模拟服务。</param>
    /// <param name="localizationService">本地化服务。</param>
    public SystemSettingsViewModel(
        IPlcService plcService,
        ITagLibraryService tagLibrary,
        IHistoryService historyService,
        IAuthService authService,
        IOperationLogService operationLogService,
        ISimulationService simulationService,
        ILocalizationService localizationService)
    {
        _plcService = plcService;
        _tagLibrary = tagLibrary;
        _historyService = historyService;
        _authService = authService;
        _operationLogService = operationLogService;
        _simulationService = simulationService;
        _localizationService = localizationService;
        _selectedLanguage = _localizationService.Languages
            .FirstOrDefault(option => string.Equals(
                option.Code,
                _localizationService.CurrentLanguage,
                StringComparison.OrdinalIgnoreCase))
            ?? _localizationService.Languages[0];

        CpuTypes = new[] { "S7200", "S7200Smart", "S7300", "S7400", "S71200", "S71500" };
        StorageItems = new ObservableCollection<StorageItem>();
        RecentLogs = new ObservableCollection<OperationLogEntry>();

        ApplyConnectionCommand = new DelegateCommand(ApplyConnection);
        RefreshStorageCommand = new DelegateCommand(RefreshStorage);
        PurgeHistoryCommand = new DelegateCommand(PurgeHistory);
        ClearLogsCommand = new DelegateCommand(ClearLogs);
        StartSimulationCommand = new DelegateCommand(StartSimulation);
        StopSimulationCommand = new DelegateCommand(StopSimulation);

        LoadConnectionSettings();
        ConnectionStatus = _plcService.IsConnected ? "已连接" : "未连接";
        CurrentUserText = FormatCurrentUser();
        _authService.AuthChanged += OnAuthChanged;
        _plcService.ConnectionChanged += OnConnectionChanged;
        _operationLogService.Changed += OnOperationLogsChanged;
        _simulationService.StateChanged += OnSimulationChanged;

        RefreshStorage();
        RefreshLogs();
        StatusMessage = HasSettingsPermission
            ? "可修改连接参数并应用到当前会话，修改会写入 connections.json。"
            : "当前账号没有系统设置权限，仅可查看。";
    }

    /// <summary>可选界面语言。</summary>
    public IReadOnlyList<LanguageOption> Languages => _localizationService.Languages;

    /// <summary>当前界面语言；切换后立即生效并持久化。</summary>
    public LanguageOption? SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (SetProperty(ref _selectedLanguage, value) && value is not null)
            {
                _localizationService.SetLanguage(value.Code);
            }
        }
    }

    /// <summary>可选 CPU 类型。</summary>
    public IReadOnlyList<string> CpuTypes { get; }

    /// <summary>PLC IP 地址。</summary>
    public string Ip
    {
        get => _ip;
        set => SetProperty(ref _ip, value);
    }

    /// <summary>通信端口。</summary>
    public int Port
    {
        get => _port;
        set => SetProperty(ref _port, value);
    }

    /// <summary>CPU 型号。</summary>
    public string CpuType
    {
        get => _cpuType;
        set => SetProperty(ref _cpuType, value);
    }

    /// <summary>机架号。</summary>
    public short Rack
    {
        get => _rack;
        set => SetProperty(ref _rack, value);
    }

    /// <summary>槽位号。</summary>
    public short Slot
    {
        get => _slot;
        set => SetProperty(ref _slot, value);
    }

    /// <summary>轮询周期（毫秒）。</summary>
    public int PollIntervalMs
    {
        get => _pollIntervalMs;
        set => SetProperty(ref _pollIntervalMs, value);
    }

    /// <summary>读取超时（毫秒）。</summary>
    public int ReadTimeoutMs
    {
        get => _readTimeoutMs;
        set => SetProperty(ref _readTimeoutMs, value);
    }

    /// <summary>断线自动重连。</summary>
    public bool AutoReconnect
    {
        get => _autoReconnect;
        set => SetProperty(ref _autoReconnect, value);
    }

    /// <summary>清理历史数据时保留的天数。</summary>
    public int PurgeDays
    {
        get => _purgeDays;
        set => SetProperty(ref _purgeDays, value);
    }

    /// <summary>当前连接状态文字。</summary>
    public string ConnectionStatus
    {
        get => _connectionStatus;
        private set => SetProperty(ref _connectionStatus, value);
    }

    /// <summary>当前登录用户文字。</summary>
    public string CurrentUserText
    {
        get => _currentUserText;
        private set => SetProperty(ref _currentUserText, value);
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>存储目录信息。</summary>
    public ObservableCollection<StorageItem> StorageItems { get; }

    /// <summary>最近操作日志。</summary>
    public ObservableCollection<OperationLogEntry> RecentLogs { get; }

    /// <summary>可选离线模拟场景。</summary>
    public IReadOnlyList<string> SimulationScenarios => _simulationService.Scenarios;

    /// <summary>当前离线模拟场景。</summary>
    public string SimulationScenario
    {
        get => _simulationScenario;
        set
        {
            if (SetProperty(ref _simulationScenario, value))
            {
                _simulationService.Scenario = value;
                if (_simulationService.IsRunning)
                {
                    SimulationStatus = $"模拟运行中，已切换场景：{value}。";
                }
            }
        }
    }

    /// <summary>离线模拟是否正在运行。</summary>
    public bool IsSimulationRunning
    {
        get => _isSimulationRunning;
        private set => SetProperty(ref _isSimulationRunning, value);
    }

    /// <summary>离线模拟状态提示。</summary>
    public string SimulationStatus
    {
        get => _simulationStatus;
        private set => SetProperty(ref _simulationStatus, value);
    }

    /// <summary>当前账号是否有系统设置权限。</summary>
    public bool HasSettingsPermission =>
        PermissionPolicy.CanManageSettings(_authService.CurrentUser?.Role);

    /// <summary>保存并应用连接参数命令。</summary>
    public DelegateCommand ApplyConnectionCommand { get; }

    /// <summary>刷新存储占用命令。</summary>
    public DelegateCommand RefreshStorageCommand { get; }

    /// <summary>清理过期历史命令。</summary>
    public DelegateCommand PurgeHistoryCommand { get; }

    /// <summary>清空内存日志命令。</summary>
    public DelegateCommand ClearLogsCommand { get; }

    /// <summary>启动离线模拟命令。</summary>
    public DelegateCommand StartSimulationCommand { get; }

    /// <summary>停止离线模拟命令。</summary>
    public DelegateCommand StopSimulationCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _authService.AuthChanged -= OnAuthChanged;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _operationLogService.Changed -= OnOperationLogsChanged;
        _simulationService.StateChanged -= OnSimulationChanged;
    }

    /// <summary>从 PLC 当前设置加载到编辑字段。</summary>
    private void LoadConnectionSettings()
    {
        var settings = _plcService.Settings;
        Ip = settings.Ip;
        Port = settings.Port;
        CpuType = settings.CpuType;
        Rack = settings.Rack;
        Slot = settings.Slot;
        PollIntervalMs = settings.PollIntervalMs;
        ReadTimeoutMs = settings.ReadTimeoutMs;
        AutoReconnect = settings.AutoReconnect;
    }

    /// <summary>校验并保存连接参数，然后应用到当前 PLC 服务。</summary>
    private async void ApplyConnection()
    {
        if (!EnsurePermission())
        {
            return;
        }

        if (!IPAddress.TryParse(Ip?.Trim(), out _))
        {
            StatusMessage = "保存失败：IP 地址格式不正确。";
            return;
        }

        if (Port is < 1 or > 65535 || Rack < 0 || Slot < 0)
        {
            StatusMessage = "保存失败：端口需为 1~65535，机架号和槽位号不能为负数。";
            return;
        }

        if (PollIntervalMs < 50 || ReadTimeoutMs < 100)
        {
            StatusMessage = "保存失败：轮询周期至少 50 ms，读取超时至少 100 ms。";
            return;
        }

        var current = _plcService.Settings;
        var updated = new PlcConnectionSettings
        {
            Ip = Ip.Trim(),
            Port = Port,
            CpuType = string.IsNullOrWhiteSpace(CpuType) ? "S71500" : CpuType,
            Rack = Rack,
            Slot = Slot,
            PollIntervalMs = PollIntervalMs,
            ReadTimeoutMs = ReadTimeoutMs,
            WriteTimeoutMs = current.WriteTimeoutMs,
            AutoReconnect = AutoReconnect,
            ReconnectBaseDelayMs = current.ReconnectBaseDelayMs,
            ReconnectMaxDelayMs = current.ReconnectMaxDelayMs,
            SourceConnectionName = current.SourceConnectionName,
            Remark = current.Remark
        };

        try
        {
            _tagLibrary.SaveConnection(updated);
            await _plcService.ApplyConnectionSettingsAsync(updated);
            StatusMessage = $"连接参数已保存并应用：{updated.Ip}:{updated.Port}（{updated.CpuType}，Rack {updated.Rack} / Slot {updated.Slot}）。";
            _operationLogService.Log("系统设置", StatusMessage);
        }
        catch (Exception ex)
        {
            StatusMessage = $"连接参数已写入文件，但应用到当前会话失败：{ex.Message}";
        }
    }

    /// <summary>刷新存储目录统计。</summary>
    private void RefreshStorage()
    {
        StorageItems.Clear();
        var baseDir = AppContext.BaseDirectory;
        StorageItems.Add(BuildStorageItem("历史数据", Path.Combine(baseDir, "logs", "history")));
        StorageItems.Add(BuildStorageItem("报警归档", Path.Combine(baseDir, "logs", "alarms")));
        StorageItems.Add(BuildStorageItem("报表输出", Path.Combine(baseDir, "reports")));
        StorageItems.Add(BuildStorageItem("本地数据库", Path.Combine(baseDir, "data"), "hangrui.db"));
        StorageItems.Add(BuildStorageItem("数据库备份", Path.Combine(baseDir, "data", "backups")));
        StorageItems.Add(BuildStorageItem("用户旧文件", baseDir, "users.json"));
        StorageItems.Add(BuildStorageItem("配方旧文件", baseDir, "recipes.json"));
        StorageItems.Add(BuildStorageItem("操作日志旧文件", Path.Combine(baseDir, "logs"), "operation.log"));
    }

    /// <summary>清理早于保留天数的历史分片。</summary>
    private void PurgeHistory()
    {
        if (!EnsurePermission())
        {
            return;
        }

        if (PurgeDays < 1)
        {
            StatusMessage = "清理失败：保留天数至少为 1 天。";
            return;
        }

        var before = DateTime.Today.AddDays(-PurgeDays);
        _historyService.PurgeBefore(before);
        StatusMessage = $"已清理 {before:yyyy-MM-dd} 之前的历史数据文件。";
        _operationLogService.Log("系统设置", StatusMessage);
        RefreshStorage();
    }

    /// <summary>清空内存日志列表（不删除日志文件）。</summary>
    private void ClearLogs()
    {
        if (!EnsurePermission())
        {
            return;
        }

        _operationLogService.Clear();
        _operationLogService.Log("系统设置", "清空操作日志内存列表。");
        StatusMessage = "已清空界面中的日志缓存，日志文件保持不动。";
    }

    /// <summary>启动离线模拟；PLC 已连接时拒绝启动。</summary>
    private void StartSimulation()
    {
        if (_plcService.IsConnected)
        {
            SimulationStatus = "PLC 当前已连接，请先断开再启动离线模拟。";
            return;
        }

        _simulationService.Scenario = SimulationScenario;
        _simulationService.Start();
        SimulationStatus = $"离线模拟已启动，场景：{SimulationScenario}。";
        _operationLogService.Log("离线模拟", SimulationStatus);
    }

    /// <summary>停止离线模拟。</summary>
    private void StopSimulation()
    {
        _simulationService.Stop();
        SimulationStatus = "离线模拟已停止。";
        _operationLogService.Log("离线模拟", SimulationStatus);
    }

    /// <summary>模拟运行状态变化回调。</summary>
    private void OnSimulationChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsSimulationRunning = _simulationService.IsRunning;
            if (!_simulationService.IsRunning)
            {
                SimulationStatus = "离线模拟已停止。";
            }
        });
    }

    /// <summary>刷新最近 100 条操作日志。</summary>
    private void RefreshLogs()
    {
        RecentLogs.Clear();
        foreach (var entry in _operationLogService.Entries.Take(100))
        {
            RecentLogs.Add(entry);
        }
    }

    /// <summary>校验系统设置权限。</summary>
    private bool EnsurePermission()
    {
        if (HasSettingsPermission)
        {
            return true;
        }

        StatusMessage = "操作被拒绝：当前账号没有系统设置权限。";
        return false;
    }

    /// <summary>格式化的当前用户信息。</summary>
    private string FormatCurrentUser()
    {
        var user = _authService.CurrentUser;
        return user is null ? "未登录" : $"{user.DisplayName}（{user.Role}）";
    }

    /// <summary>构建存储目录统计项。</summary>
    private static StorageItem BuildStorageItem(string name, string directory, string? onlyFile = null)
    {
        try
        {
            if (onlyFile is not null)
            {
                var path = Path.Combine(directory, onlyFile);
                var exists = File.Exists(path);
                var size = exists ? new FileInfo(path).Length : 0;
                return new StorageItem(name, path, exists ? 1 : 0, FormatSize(size));
            }

            if (!Directory.Exists(directory))
            {
                return new StorageItem(name, directory, 0, "0 B");
            }

            var files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
            var total = files.Sum(file => new FileInfo(file).Length);
            return new StorageItem(name, directory, files.Length, FormatSize(total));
        }
        catch (Exception)
        {
            return new StorageItem(name, directory, 0, "--");
        }
    }

    /// <summary>把字节数格式化为易读文本。</summary>
    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:F1} KB";
        }

        return $"{bytes / 1024.0 / 1024.0:F2} MB";
    }

    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            CurrentUserText = FormatCurrentUser();
            RaisePropertyChanged(nameof(HasSettingsPermission));
        });
    }

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ConnectionStatus = e.IsConnected ? "已连接" : "未连接";
            StatusMessage = e.Message;
        });
    }

    private void OnOperationLogsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RefreshLogs);
    }

    /// <summary>存储目录统计项。</summary>
    /// <param name="Name">目录用途名称。</param>
    /// <param name="Path">完整路径。</param>
    /// <param name="FileCount">文件数量。</param>
    /// <param name="SizeText">占用空间文字。</param>
    public sealed record StorageItem(string Name, string Path, int FileCount, string SizeText)
    {
        /// <summary>返回按当前语言显示的用途名称，便于辅助功能与调试显示。</summary>
        public override string ToString() => LocalizationManager.Translate(Name);
    }
}
