using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending.Views;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 系统设置 ViewModel：管理 PLC 连接参数、离线模拟与存储目录清理。
/// </summary>
public sealed class SystemSettingsViewModel : BindableBase, IDestructible
{
    private readonly IPlcService _plcService;
    private readonly ITagLibraryService _tagLibrary;
    private readonly IAuthService _authService;
    private readonly IOperationLogService _operationLogService;
    private readonly ISimulationService _simulationService;
    private readonly ILocalizationService _localizationService;
    private readonly ILimitSettingsService _limitSettings;
    private readonly ITipsService _tipsService;
    private readonly IFontSizeService _fontSizeService;

    private LanguageOption? _selectedLanguage;
    private string _ip = string.Empty;
    private int _port = 102;
    private string _cpuType = "S71500";
    private short _rack;
    private short _slot = 1;
    private int _pollIntervalMs = 500;
    private int _readTimeoutMs = 2000;
    private bool _autoReconnect = true;
    private string _statusMessage = string.Empty;
    private string _connectionStatus = "Disconnected";
    private string _currentUserText = "Not logged in";
    private string _simulationScenario = SimulationService.ScenarioNormal;
    private bool _isSimulationRunning;
    private string _simulationStatus = "Offline simulation is not running.";
    private string _maxPressure = string.Empty;
    private string _maxY1Position = string.Empty;
    private string _maxXPosition = string.Empty;
    private string _maxBendAngle = string.Empty;
    private string _maxAngleDeviation = string.Empty;
    private int _minFontSize = FontSizeService.DefaultMinFontSize;

    // 用户管理页签状态
    private readonly List<UserAccount> _allUsers = new();
    private UserAccount? _selectedUser;
    private string _userQueryText = string.Empty;
    private string _userStatusMessage = string.Empty;

    /// <summary>
    /// 创建 ViewModel 并加载当前连接参数与存储信息。
    /// </summary>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="tagLibrary">点位资产库服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="simulationService">离线模拟服务。</param>
    /// <param name="localizationService">本地化服务。</param>
    /// <param name="limitSettings">限位参数服务。</param>
    /// <param name="tipsService">轻量提示服务。</param>
    /// <param name="fontSizeService">最小字体服务。</param>
    public SystemSettingsViewModel(
        IPlcService plcService,
        ITagLibraryService tagLibrary,
        IAuthService authService,
        IOperationLogService operationLogService,
        ISimulationService simulationService,
        ILocalizationService localizationService,
        ILimitSettingsService limitSettings,
        ITipsService tipsService,
        IFontSizeService fontSizeService)
    {
        _plcService = plcService;
        _tagLibrary = tagLibrary;
        _authService = authService;
        _operationLogService = operationLogService;
        _simulationService = simulationService;
        _localizationService = localizationService;
        _limitSettings = limitSettings;
        _tipsService = tipsService;
        _fontSizeService = fontSizeService;
        _minFontSize = fontSizeService.MinFontSize;
        _selectedLanguage = _localizationService.Languages
            .FirstOrDefault(option => string.Equals(
                option.Code,
                _localizationService.CurrentLanguage,
                StringComparison.OrdinalIgnoreCase))
            ?? _localizationService.Languages[0];

        CpuTypes = new[] { "S7200", "S7200Smart", "S7300", "S7400", "S71200", "S71500" };
        StorageItems = new ObservableCollection<StorageItem>();
        Users = new ObservableCollection<UserAccount>();

        ApplyConnectionCommand = new DelegateCommand(ApplyConnection);
        RefreshStorageCommand = new DelegateCommand(RefreshStorage);
        StartSimulationCommand = new DelegateCommand(StartSimulation);
        StopSimulationCommand = new DelegateCommand(StopSimulation);
        SaveLimitSettingsCommand = new DelegateCommand(SaveLimitSettings);
        QueryUsersCommand = new DelegateCommand(ApplyUserQuery);
        AddUserCommand = new DelegateCommand(AddUser, () => HasUserManagePermission);
        EditUserCommand = new DelegateCommand(EditUser, CanEditOrDeleteUser);
        DeleteUserCommand = new DelegateCommand(DeleteUser, CanEditOrDeleteUser);

        LoadConnectionSettings();
        LoadLimitSettings();
        ConnectionStatus = _plcService.IsConnected ? "Connected" : "Disconnected";
        CurrentUserText = FormatCurrentUser();
        _authService.AuthChanged += OnAuthChanged;
        _authService.UsersChanged += OnUsersChanged;
        _plcService.ConnectionChanged += OnConnectionChanged;
        _simulationService.StateChanged += OnSimulationChanged;

        RefreshStorage();
        StatusMessage = HasSettingsPermission
            ? "Connection parameters can be modified and applied to the current session; changes are written to connections.json."
            : "The current account has no system settings permission and is read-only.";
        RefreshUsers();
        UserStatusMessage = HasUserManagePermission
            ? "Enter a condition to query users, or click \"Add\" to create an account."
            : "The current account has no user management permission and is read-only.";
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

    /// <summary>可选最小字号（13 / 15）。</summary>
    public IReadOnlyList<int> FontSizeOptions => _fontSizeService.FontSizeOptions;

    /// <summary>当前最小字号；切换后立即生效并持久化。</summary>
    public int MinFontSize
    {
        get => _minFontSize;
        set
        {
            if (SetProperty(ref _minFontSize, value))
            {
                _fontSizeService.SetMinFontSize(value);
                StatusMessage = $"Minimum font size set to {value}, applied immediately.";
                _tipsService.ShowSuccess(StatusMessage);
                _operationLogService.Log("System Settings", StatusMessage);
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
                    SimulationStatus = $"Simulation running; scenario switched to: {value}.";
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

    /// <summary>最大允许压力（MPa）编辑文本。</summary>
    public string MaxPressure
    {
        get => _maxPressure;
        set => SetProperty(ref _maxPressure, value);
    }

    /// <summary>Y1 轴最大允许位置（mm）编辑文本。</summary>
    public string MaxY1Position
    {
        get => _maxY1Position;
        set => SetProperty(ref _maxY1Position, value);
    }

    /// <summary>X 轴最大允许位置（mm）编辑文本。</summary>
    public string MaxXPosition
    {
        get => _maxXPosition;
        set => SetProperty(ref _maxXPosition, value);
    }

    /// <summary>最大允许折弯角度（度）编辑文本。</summary>
    public string MaxBendAngle
    {
        get => _maxBendAngle;
        set => SetProperty(ref _maxBendAngle, value);
    }

    /// <summary>最大允许角度偏差（度）编辑文本。</summary>
    public string MaxAngleDeviation
    {
        get => _maxAngleDeviation;
        set => SetProperty(ref _maxAngleDeviation, value);
    }

    /// <summary>当前账号是否有系统设置权限。</summary>
    public bool HasSettingsPermission =>
        PermissionPolicy.CanManageSettings(_authService.CurrentUser?.Role);

    /// <summary>保存并应用连接参数命令。</summary>
    public DelegateCommand ApplyConnectionCommand { get; }

    /// <summary>刷新存储占用命令。</summary>
    public DelegateCommand RefreshStorageCommand { get; }

    /// <summary>启动离线模拟命令。</summary>
    public DelegateCommand StartSimulationCommand { get; }

    /// <summary>停止离线模拟命令。</summary>
    public DelegateCommand StopSimulationCommand { get; }

    /// <summary>保存限位参数命令。</summary>
    public DelegateCommand SaveLimitSettingsCommand { get; }

    /// <summary>当前显示的用户列表。</summary>
    public ObservableCollection<UserAccount> Users { get; }

    /// <summary>当前选中的用户。</summary>
    public UserAccount? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (SetProperty(ref _selectedUser, value))
            {
                RaiseUserCommands();
            }
        }
    }

    /// <summary>用户查询条件。</summary>
    public string UserQueryText
    {
        get => _userQueryText;
        set => SetProperty(ref _userQueryText, value);
    }

    /// <summary>用户管理页签状态提示。</summary>
    public string UserStatusMessage
    {
        get => _userStatusMessage;
        private set => SetProperty(ref _userStatusMessage, value);
    }

    /// <summary>当前账号是否有用户管理权限。</summary>
    public bool HasUserManagePermission => PermissionPolicy.CanManageUsers(_authService.CurrentUser?.Role);

    /// <summary>查询用户命令。</summary>
    public DelegateCommand QueryUsersCommand { get; }

    /// <summary>新增用户命令。</summary>
    public DelegateCommand AddUserCommand { get; }

    /// <summary>编辑用户命令。</summary>
    public DelegateCommand EditUserCommand { get; }

    /// <summary>删除用户命令。</summary>
    public DelegateCommand DeleteUserCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _authService.AuthChanged -= OnAuthChanged;
        _authService.UsersChanged -= OnUsersChanged;
        _plcService.ConnectionChanged -= OnConnectionChanged;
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

    /// <summary>从限位参数服务加载到编辑字段。</summary>
    private void LoadLimitSettings()
    {
        var limits = _limitSettings.Settings;
        MaxPressure = limits.MaxPressure.ToString(CultureInfo.InvariantCulture);
        MaxY1Position = limits.MaxY1Position.ToString(CultureInfo.InvariantCulture);
        MaxXPosition = limits.MaxXPosition.ToString(CultureInfo.InvariantCulture);
        MaxBendAngle = limits.MaxBendAngle.ToString(CultureInfo.InvariantCulture);
        MaxAngleDeviation = limits.MaxAngleDeviation.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>校验并保存限位参数到 limits.json，立即生效。</summary>
    private void SaveLimitSettings()
    {
        if (!EnsurePermission())
        {
            return;
        }

        if (!TryParseLimit(MaxPressure, out var maxPressure)
            || !TryParseLimit(MaxY1Position, out var maxY1Position)
            || !TryParseLimit(MaxXPosition, out var maxXPosition)
            || !TryParseLimit(MaxBendAngle, out var maxBendAngle)
            || !TryParseLimit(MaxAngleDeviation, out var maxAngleDeviation)
            || maxPressure <= 0 || maxY1Position <= 0 || maxXPosition <= 0
            || maxBendAngle <= 0 || maxAngleDeviation <= 0)
        {
            StatusMessage = "Save failed: all limit values must be numbers greater than 0.";
            return;
        }

        try
        {
            _limitSettings.Save(new MachineLimitSettings
            {
                MaxPressure = maxPressure,
                MaxY1Position = maxY1Position,
                MaxXPosition = maxXPosition,
                MaxBendAngle = maxBendAngle,
                MaxAngleDeviation = maxAngleDeviation
            });
            StatusMessage = "Limit settings saved to limits.json and applied immediately.";
            _tipsService.ShowSuccess(StatusMessage);
            _operationLogService.Log(
                "System Settings",
                $"Limit settings updated: pressure≤{maxPressure:F1} MPa, Y1≤{maxY1Position:F1} mm, X≤{maxXPosition:F1} mm, angle≤{maxBendAngle:F1}°, deviation≤{maxAngleDeviation:F1}°.");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Save failed: {ex.Message}";
        }
    }

    /// <summary>解析限位编辑文本，支持小数点与逗号作为小数分隔符。</summary>
    private static bool TryParseLimit(string? text, out double value)
    {
        var normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(
            normalized,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value)
            && !double.IsNaN(value)
            && !double.IsInfinity(value);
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
            StatusMessage = "Save failed: invalid IP address format.";
            return;
        }

        if (Port is < 1 or > 65535 || Rack < 0 || Slot < 0)
        {
            StatusMessage = "Save failed: port must be 1-65535; rack and slot cannot be negative.";
            return;
        }

        if (PollIntervalMs < 50 || ReadTimeoutMs < 100)
        {
            StatusMessage = "Save failed: poll interval must be at least 50 ms and read timeout at least 100 ms.";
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
            StatusMessage = $"Connection parameters saved and applied: {updated.Ip}:{updated.Port} ({updated.CpuType}, Rack {updated.Rack} / Slot {updated.Slot}).";
            _tipsService.ShowSuccess(StatusMessage);
            _operationLogService.Log("System Settings", StatusMessage);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Connection parameters were written to file, but applying them to the current session failed: {ex.Message}";
        }
    }

    /// <summary>刷新存储目录统计。</summary>
    private void RefreshStorage()
    {
        StorageItems.Clear();
        var baseDir = AppContext.BaseDirectory;
        StorageItems.Add(BuildStorageItem("Legacy Alarm Archive", Path.Combine(baseDir, "logs", "alarms")));
        StorageItems.Add(BuildStorageItem("Report Output", Path.Combine(baseDir, "reports")));
        StorageItems.Add(BuildStorageItem("Local Database", Path.Combine(baseDir, "data"), "hangrui.db"));
        StorageItems.Add(BuildStorageItem("Database Backups", Path.Combine(baseDir, "data", "backups")));
        StorageItems.Add(BuildStorageItem("Legacy User File", baseDir, "users.json"));
        StorageItems.Add(BuildStorageItem("Legacy Recipe File", baseDir, "recipes.json"));
        StorageItems.Add(BuildStorageItem("Legacy Operation Log", Path.Combine(baseDir, "logs"), "operation.log"));
    }

    /// <summary>启动离线模拟；PLC 已连接时拒绝启动。</summary>
    private void StartSimulation()
    {
        if (_plcService.IsConnected)
        {
            SimulationStatus = "PLC is currently connected; disconnect before starting offline simulation.";
            return;
        }

        _simulationService.Scenario = SimulationScenario;
        _simulationService.Start();
        SimulationStatus = $"Offline simulation started; scenario: {SimulationScenario}.";
        _operationLogService.Log("Offline Simulation", SimulationStatus);
    }

    /// <summary>停止离线模拟。</summary>
    private void StopSimulation()
    {
        _simulationService.Stop();
        SimulationStatus = "Offline simulation stopped.";
        _operationLogService.Log("Offline Simulation", SimulationStatus);
    }

    /// <summary>模拟运行状态变化回调。</summary>
    private void OnSimulationChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsSimulationRunning = _simulationService.IsRunning;
            if (!_simulationService.IsRunning)
            {
                SimulationStatus = "Offline simulation stopped.";
            }
        });
    }

    /// <summary>校验系统设置权限。</summary>
    private bool EnsurePermission()
    {
        if (HasSettingsPermission)
        {
            return true;
        }

        StatusMessage = "Operation denied: the current account has no system settings permission.";
        return false;
    }

    /// <summary>格式化的当前用户信息。</summary>
    private string FormatCurrentUser()
    {
        var user = _authService.CurrentUser;
        return user is null ? "Not logged in" : $"{user.DisplayName}（{user.Role}）";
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
            RaisePropertyChanged(nameof(HasUserManagePermission));
            RaiseUserCommands();
        });
    }

    /// <summary>按查询条件过滤用户。</summary>
    private void ApplyUserQuery()
    {
        var keyword = UserQueryText.Trim();
        Users.Clear();

        var matched = _allUsers.Where(item =>
            string.IsNullOrWhiteSpace(keyword)
            || item.UserName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.DisplayName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.RoleText.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.Role.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.StatusText.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        foreach (var user in matched)
        {
            Users.Add(user);
        }

        SelectedUser = null;
        UserStatusMessage = string.IsNullOrWhiteSpace(keyword)
            ? $"{Users.Count} users in total."
            : $"{Users.Count} matching users found.";
    }

    /// <summary>新增用户。</summary>
    private void AddUser()
    {
        var viewModel = new UserEditViewModel(null, true, _allUsers.Select(item => item.UserName));
        if (!ShowUserEditor(viewModel))
        {
            return;
        }

        var account = viewModel.ToAccount();
        if (!_authService.AddUser(account))
        {
            UserStatusMessage = "Save failed: duplicate login name or account protection rule violation.";
            return;
        }

        RefreshUsers();
        UserStatusMessage = $"User \"{account.UserName}\" added to the database.";
        _tipsService.ShowSuccess(UserStatusMessage);
        _operationLogService.Log("User Management", UserStatusMessage);
    }

    /// <summary>编辑当前选中用户。</summary>
    private void EditUser()
    {
        if (SelectedUser is null)
        {
            return;
        }

        var originalUserName = SelectedUser.UserName;
        var viewModel = new UserEditViewModel(SelectedUser, false, _allUsers.Select(item => item.UserName));
        if (!ShowUserEditor(viewModel))
        {
            return;
        }

        var account = viewModel.ToAccount();
        if (!_authService.UpdateUser(originalUserName, account))
        {
            UserStatusMessage = "Save failed: duplicate login name or account protection rule violation.";
            return;
        }

        RefreshUsers();
        UserStatusMessage = $"User \"{account.UserName}\" updated in the database.";
        _tipsService.ShowSuccess(UserStatusMessage);
        _operationLogService.Log("User Management", UserStatusMessage);
    }

    /// <summary>删除当前选中用户。</summary>
    private void DeleteUser()
    {
        if (SelectedUser is null)
        {
            return;
        }

        var name = SelectedUser.UserName;
        var confirm = LocalizationManager.Translate($"Delete user \"{name}\"? This operation cannot be undone.");
        if (MessageBox.Show(
                confirm,
                LocalizationManager.Translate("User Management"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        if (!_authService.DeleteUser(name))
        {
            UserStatusMessage = "Delete failed: cannot delete the current user or the last administrator.";
            return;
        }

        RefreshUsers();
        UserStatusMessage = $"User \"{name}\" deleted.";
        _tipsService.ShowSuccess(UserStatusMessage);
        _operationLogService.Log("User Management", UserStatusMessage);
    }

    /// <summary>显示用户编辑弹窗。</summary>
    /// <param name="viewModel">编辑弹窗 ViewModel。</param>
    /// <returns>用户点击确定返回 true。</returns>
    private static bool ShowUserEditor(UserEditViewModel viewModel)
    {
        var window = new UserEditWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = viewModel
        };
        return window.ShowDialog() == true;
    }

    /// <summary>是否允许编辑或删除：需管理权限且已选中用户。</summary>
    private bool CanEditOrDeleteUser() => HasUserManagePermission && SelectedUser is not null;

    /// <summary>刷新用户列表。</summary>
    private void RefreshUsers()
    {
        var selectedName = SelectedUser?.UserName;
        _allUsers.Clear();
        _allUsers.AddRange(_authService.Users);
        ApplyUserQuery();

        SelectedUser = _allUsers.FirstOrDefault(item =>
            string.Equals(item.UserName, selectedName, StringComparison.OrdinalIgnoreCase));
        RaisePropertyChanged(nameof(HasUserManagePermission));
        RaiseUserCommands();
    }

    /// <summary>刷新用户命令可用状态。</summary>
    private void RaiseUserCommands()
    {
        AddUserCommand.RaiseCanExecuteChanged();
        EditUserCommand.RaiseCanExecuteChanged();
        DeleteUserCommand.RaiseCanExecuteChanged();
    }

    private void OnUsersChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RefreshUsers);
    }

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ConnectionStatus = e.IsConnected ? "Connected" : "Disconnected";
            StatusMessage = e.Message;
        });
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
