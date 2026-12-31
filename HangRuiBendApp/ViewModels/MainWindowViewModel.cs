using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.ViewModels;

/// <summary>
/// 主窗口 ViewModel：负责登录/注销、弯管模式选择、弯模半径录入与顶部设备状态条显示。
/// </summary>
public sealed class MainWindowViewModel : BindableBase, IDestructible
{
    // 未连接状态配色：背景、边框、文字、指示灯。
    private static readonly Brush DisconnectedBackground = new SolidColorBrush(Color.FromRgb(254, 249, 195));
    private static readonly Brush DisconnectedBorder = new SolidColorBrush(Color.FromRgb(253, 224, 71));
    private static readonly Brush DisconnectedForeground = new SolidColorBrush(Color.FromRgb(133, 77, 14));
    private static readonly Brush DisconnectedIndicator = new SolidColorBrush(Color.FromRgb(250, 204, 21));

    // 运行状态配色：背景、边框、文字、指示灯。
    private static readonly Brush RunningBackground = new SolidColorBrush(Color.FromRgb(220, 252, 231));
    private static readonly Brush RunningBorder = new SolidColorBrush(Color.FromRgb(134, 239, 172));
    private static readonly Brush RunningForeground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
    private static readonly Brush RunningIndicator = new SolidColorBrush(Color.FromRgb(34, 197, 94));

    // 故障状态配色：背景、边框、文字、指示灯。
    private static readonly Brush FaultBackground = new SolidColorBrush(Color.FromRgb(254, 226, 226));
    private static readonly Brush FaultBorder = new SolidColorBrush(Color.FromRgb(252, 165, 165));
    private static readonly Brush FaultForeground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
    private static readonly Brush FaultIndicator = new SolidColorBrush(Color.FromRgb(239, 68, 68));

    // 报警弹窗警告级配色。
    private static readonly Brush NoticeWarningBackground = new SolidColorBrush(Color.FromRgb(254, 243, 199));
    private static readonly Brush NoticeWarningBorder = new SolidColorBrush(Color.FromRgb(245, 158, 11));
    private static readonly Brush NoticeWarningForeground = new SolidColorBrush(Color.FromRgb(146, 64, 14));

    // 报警弹窗故障级配色。
    private static readonly Brush NoticeFaultBackground = new SolidColorBrush(Color.FromRgb(254, 226, 226));
    private static readonly Brush NoticeFaultBorder = new SolidColorBrush(Color.FromRgb(239, 68, 68));
    private static readonly Brush NoticeFaultForeground = new SolidColorBrush(Color.FromRgb(153, 27, 27));

    /// <summary>Prism 事件总线，用于订阅设备状态变化。</summary>
    private readonly IEventAggregator _eventAggregator;

    /// <summary>认证服务，提供当前用户与登录状态。</summary>
    private readonly IAuthService _authService;

    /// <summary>登录对话框服务。</summary>
    private readonly ILoginDialogService _loginDialogService;

    /// <summary>弯模半径对话框服务。</summary>
    private readonly IMoldRadiusDialogService _moldRadiusDialogService;

    /// <summary>操作日志服务，用于记录登录与注销行为。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>报警服务，用于实时报警弹窗提醒。</summary>
    private readonly IAlarmService _alarmService;

    /// <summary>Prism 区域管理器，用于从状态框跳转到报警中心。</summary>
    private readonly IRegionManager _regionManager;

    /// <summary>已经弹窗提醒过的报警 ID，避免重复弹出。</summary>
    private readonly HashSet<Guid> _notifiedAlarmIds = new();

    /// <summary>非故障级报警弹窗自动关闭计时器。</summary>
    private readonly DispatcherTimer _alarmNoticeTimer;

    /// <summary>设备状态事件的订阅令牌，销毁时用于退订。</summary>
    private readonly SubscriptionToken _statusToken;

    /// <summary>当前弹窗对应的报警 ID。</summary>
    private Guid? _noticeAlarmId;

    /// <summary>报警弹窗是否可见。</summary>
    private bool _isAlarmNoticeVisible;

    /// <summary>报警弹窗标题。</summary>
    private string _alarmNoticeTitle = string.Empty;

    /// <summary>报警弹窗内容。</summary>
    private string _alarmNoticeMessage = string.Empty;

    /// <summary>报警弹窗时间文字。</summary>
    private string _alarmNoticeTime = string.Empty;

    /// <summary>报警弹窗角标文字。</summary>
    private string _alarmNoticeBadge = "!";

    /// <summary>报警弹窗背景画刷。</summary>
    private Brush _alarmNoticeBackground = NoticeFaultBackground;

    /// <summary>报警弹窗边框画刷。</summary>
    private Brush _alarmNoticeBorder = NoticeFaultBorder;

    /// <summary>报警弹窗文字画刷。</summary>
    private Brush _alarmNoticeForeground = NoticeFaultForeground;

    /// <summary>当前选中的弯管模式（推弯 / 拉弯）。</summary>
    private string? _selectedBendMode;

    /// <summary>弯模半径显示文字。</summary>
    private string _moldRadiusText = "--";

    /// <summary>总数量输入框文本。</summary>
    private string _totalQuantityInput = "0";

    /// <summary>总数量显示文字（已完成/总数）。</summary>
    private string _totalQuantityText = "0/0";

    /// <summary>总数量数值。</summary>
    private int _totalQuantity = 0;

    /// <summary>状态条背景画刷。</summary>
    private Brush _statusBackground = DisconnectedBackground;

    /// <summary>状态条边框画刷。</summary>
    private Brush _statusBorderBrush = DisconnectedBorder;

    /// <summary>状态条文字画刷。</summary>
    private Brush _statusForeground = DisconnectedForeground;

    /// <summary>状态指示灯画刷。</summary>
    private Brush _statusIndicatorBrush = DisconnectedIndicator;

    /// <summary>状态条标题文字。</summary>
    private string _statusTitle = "Device Disconnected";

    /// <summary>状态条说明文字。</summary>
    private string _statusMessage = "Please check the PLC connection or communication settings.";

    /// <summary>状态条图标文字。</summary>
    private string _statusIcon = "!";

    /// <summary>
    /// 创建 ViewModel：注册登录相关命令并订阅设备状态事件。
    /// </summary>
    /// <param name="eventAggregator">Prism 事件总线。</param>
    /// <param name="deviceStatusService">设备状态服务，用于读取初始状态。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="loginDialogService">登录对话框服务。</param>
    /// <param name="moldRadiusDialogService">弯模半径对话框服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="alarmService">报警服务。</param>
    /// <param name="regionManager">Prism 区域管理器，用于跳转到报警中心。</param>
    public MainWindowViewModel(
        IEventAggregator eventAggregator,
        IDeviceStatusService deviceStatusService,
        IAuthService authService,
        ILoginDialogService loginDialogService,
        IMoldRadiusDialogService moldRadiusDialogService,
        IOperationLogService operationLogService,
        IAlarmService alarmService,
        IRegionManager regionManager)
    {
        _eventAggregator = eventAggregator;
        _authService = authService;
        _loginDialogService = loginDialogService;
        _moldRadiusDialogService = moldRadiusDialogService;
        _operationLogService = operationLogService;
        _alarmService = alarmService;
        _regionManager = regionManager;
        BendModes = new[] { "Push Bending", "Pull Bending" };

        LoginCommand = new DelegateCommand(Login, () => !_authService.IsLoggedIn);
        LogoutCommand = new DelegateCommand(Logout, () => _authService.IsLoggedIn);
        OpenAlarmCenterCommand = new DelegateCommand(OpenAlarmCenter);
        AcknowledgeAlarmNoticeCommand = new DelegateCommand(AcknowledgeAlarmNotice, CanAcknowledgeAlarmNotice);
        DismissAlarmNoticeCommand = new DelegateCommand(DismissAlarmNotice);

        _alarmNoticeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(10)
        };
        _alarmNoticeTimer.Tick += OnAlarmNoticeTimerTick;

        ApplyStatus(deviceStatusService.GetCurrent());
        _statusToken = eventAggregator.GetEvent<DeviceStatusChangedEvent>()
            .Subscribe(ApplyStatus, ThreadOption.UIThread, false);
        _authService.AuthChanged += OnAuthChanged;
        _alarmService.Changed += OnAlarmsChanged;

        // 启动时已存在的历史活动报警不在本次启动弹窗，只对运行中新增的报警提醒。
        foreach (var existing in _alarmService.ActiveAlarms)
        {
            _notifiedAlarmIds.Add(existing.Id);
        }
    }

    /// <summary>登录命令：弹出登录对话框并记录登录日志。</summary>
    public DelegateCommand LoginCommand { get; }

    /// <summary>注销命令：仅在已登录时可用。</summary>
    public DelegateCommand LogoutCommand { get; }

    /// <summary>点击状态框跳转到报警中心的命令。</summary>
    public DelegateCommand OpenAlarmCenterCommand { get; }

    /// <summary>确认当前弹窗报警的命令。</summary>
    public DelegateCommand AcknowledgeAlarmNoticeCommand { get; }

    /// <summary>关闭当前报警弹窗的命令。</summary>
    public DelegateCommand DismissAlarmNoticeCommand { get; }

    /// <summary>可选弯管模式列表（推弯、拉弯）。</summary>
    public string[] BendModes { get; }

    /// <summary>当前选中的弯管模式。</summary>
    public string? SelectedBendMode
    {
        get => _selectedBendMode;
        set => SetProperty(ref _selectedBendMode, value);
    }

    /// <summary>
    /// 应用弯管模式：选择“拉弯”时提示录入弯模半径，“推弯”时半径置零。
    /// </summary>
    /// <param name="mode">弯管模式名称。</param>
    public void ApplyBendMode(string? mode)
    {
        SelectedBendMode = mode;

        if (string.Equals(mode, "Pull Bending", StringComparison.Ordinal))
        {
            PromptMoldRadius();
        }
        else if (string.Equals(mode, "Push Bending", StringComparison.Ordinal))
        {
            MoldRadiusText = "0 mm";
        }
    }

    /// <summary>弯模半径显示文字。</summary>
    public string MoldRadiusText
    {
        get => _moldRadiusText;
        set => SetProperty(ref _moldRadiusText, value);
    }

    /// <summary>总数量输入框文本，输入合法整数时同步更新显示。</summary>
    public string TotalQuantityInput
    {
        get => _totalQuantityInput;
        set
        {
            if (!SetProperty(ref _totalQuantityInput, value))
            {
                return;
            }

            if (int.TryParse(value?.Trim(), out var quantity) && quantity >= 0)
            {
                _totalQuantity = quantity;
                TotalQuantityText = $"0/{quantity}";
            }
        }
    }

    /// <summary>总数量显示文字（已完成/总数）。</summary>
    public string TotalQuantityText
    {
        get => _totalQuantityText;
        set => SetProperty(ref _totalQuantityText, value);
    }

    /// <summary>当前登录用户显示名，未登录时为“----”。</summary>
    public string CurrentUserName => _authService.CurrentUser?.DisplayName ?? "----";

    /// <summary>当前登录用户角色，未登录时为“--”。</summary>
    public string CurrentUserRole => _authService.CurrentUser?.Role.ToString() ?? "--";

    /// <summary>当前是否已登录。</summary>
    public bool IsLoggedIn => _authService.IsLoggedIn;

    /// <summary>报警弹窗是否可见。</summary>
    public bool IsAlarmNoticeVisible
    {
        get => _isAlarmNoticeVisible;
        private set => SetProperty(ref _isAlarmNoticeVisible, value);
    }

    /// <summary>报警弹窗标题。</summary>
    public string AlarmNoticeTitle
    {
        get => _alarmNoticeTitle;
        private set => SetProperty(ref _alarmNoticeTitle, value);
    }

    /// <summary>报警弹窗内容。</summary>
    public string AlarmNoticeMessage
    {
        get => _alarmNoticeMessage;
        private set => SetProperty(ref _alarmNoticeMessage, value);
    }

    /// <summary>报警弹窗时间文字。</summary>
    public string AlarmNoticeTime
    {
        get => _alarmNoticeTime;
        private set => SetProperty(ref _alarmNoticeTime, value);
    }

    /// <summary>报警弹窗角标文字。</summary>
    public string AlarmNoticeBadge
    {
        get => _alarmNoticeBadge;
        private set => SetProperty(ref _alarmNoticeBadge, value);
    }

    /// <summary>报警弹窗背景画刷。</summary>
    public Brush AlarmNoticeBackground
    {
        get => _alarmNoticeBackground;
        private set => SetProperty(ref _alarmNoticeBackground, value);
    }

    /// <summary>报警弹窗边框画刷。</summary>
    public Brush AlarmNoticeBorder
    {
        get => _alarmNoticeBorder;
        private set => SetProperty(ref _alarmNoticeBorder, value);
    }

    /// <summary>报警弹窗文字画刷。</summary>
    public Brush AlarmNoticeForeground
    {
        get => _alarmNoticeForeground;
        private set => SetProperty(ref _alarmNoticeForeground, value);
    }

    /// <summary>状态条背景画刷。</summary>
    public Brush StatusBackground
    {
        get => _statusBackground;
        set => SetProperty(ref _statusBackground, value);
    }

    /// <summary>状态条边框画刷。</summary>
    public Brush StatusBorderBrush
    {
        get => _statusBorderBrush;
        set => SetProperty(ref _statusBorderBrush, value);
    }

    /// <summary>状态条文字画刷。</summary>
    public Brush StatusForeground
    {
        get => _statusForeground;
        set => SetProperty(ref _statusForeground, value);
    }

    /// <summary>状态指示灯画刷。</summary>
    public Brush StatusIndicatorBrush
    {
        get => _statusIndicatorBrush;
        set => SetProperty(ref _statusIndicatorBrush, value);
    }

    /// <summary>状态条标题文字。</summary>
    public string StatusTitle
    {
        get => _statusTitle;
        set => SetProperty(ref _statusTitle, value);
    }

    /// <summary>状态条说明文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>状态条图标文字。</summary>
    public string StatusIcon
    {
        get => _statusIcon;
        set => SetProperty(ref _statusIcon, value);
    }

    /// <summary>页面销毁时退订事件并解除登录状态订阅。</summary>
    public void Destroy()
    {
        _eventAggregator.GetEvent<DeviceStatusChangedEvent>().Unsubscribe(_statusToken);
        _authService.AuthChanged -= OnAuthChanged;
        _alarmService.Changed -= OnAlarmsChanged;
        _alarmNoticeTimer.Stop();
        _alarmNoticeTimer.Tick -= OnAlarmNoticeTimerTick;
    }

    /// <summary>弹出弯模半径输入对话框并回填显示文字。</summary>
    private void PromptMoldRadius()
    {
        var radius = _moldRadiusDialogService.ShowMoldRadiusDialog();
        if (radius.HasValue)
        {
            MoldRadiusText = $"{radius.Value:0.##} mm";
        }
    }

    /// <summary>执行登录：显示登录对话框，成功后记录日志。</summary>
    private void Login()
    {
        if (_loginDialogService.ShowLogin())
        {
            _operationLogService.Log("Permission", $"User {CurrentUserName} logged in.");
        }
    }

    /// <summary>执行注销：退出登录并记录日志。</summary>
    private void Logout()
    {
        var userName = CurrentUserName;
        _authService.Logout();
        _operationLogService.Log("Permission", $"User {userName} logged out.");
    }

    /// <summary>点击顶部状态框：校验登录与权限后跳转到报警中心。</summary>
    private void OpenAlarmCenter()
    {
        if (!_authService.IsLoggedIn)
        {
            MessageBox.Show(
                LocalizationManager.Translate("Please log in before continuing."),
                LocalizationManager.Translate("Login Required"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            if (_loginDialogService.ShowLogin())
            {
                _operationLogService.Log(
                    "Permission",
                    $"User {_authService.CurrentUser?.DisplayName} logged in.");
            }

            return;
        }

        if (!PermissionPolicy.CanAccessView(_authService.CurrentUser?.Role, ViewNames.AlarmCenter))
        {
            MessageBox.Show(
                LocalizationManager.Translate("Your current role does not have access to this page."),
                LocalizationManager.Translate("Permission Notice"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var parameters = new NavigationParameters
        {
            { "functionKey", ViewNames.AlarmCenter }
        };
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.AlarmCenter, parameters);
    }

    /// <summary>登录状态变化回调：刷新用户信息显示与命令可用状态。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        RaisePropertyChanged(nameof(CurrentUserName));
        RaisePropertyChanged(nameof(CurrentUserRole));
        RaisePropertyChanged(nameof(IsLoggedIn));
        LoginCommand.RaiseCanExecuteChanged();
        LogoutCommand.RaiseCanExecuteChanged();
        AcknowledgeAlarmNoticeCommand.RaiseCanExecuteChanged();
    }

    /// <summary>报警变化回调：在新报警出现时弹出提醒。</summary>
    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RefreshAlarmNotice);
    }

    /// <summary>查找尚未提醒的未确认活动报警并显示弹窗。</summary>
    private void RefreshAlarmNotice()
    {
        var alarm = _alarmService.ActiveAlarms
            .Where(item => item.AcknowledgedAt is null && !_notifiedAlarmIds.Contains(item.Id))
            .OrderByDescending(item => item.OccurredAt)
            .FirstOrDefault();

        if (alarm is null)
        {
            return;
        }

        _notifiedAlarmIds.Add(alarm.Id);
        _noticeAlarmId = alarm.Id;

        if (alarm.Level == AlarmLevel.Fault)
        {
            AlarmNoticeBackground = NoticeFaultBackground;
            AlarmNoticeBorder = NoticeFaultBorder;
            AlarmNoticeForeground = NoticeFaultForeground;
            AlarmNoticeBadge = "!";
        }
        else
        {
            AlarmNoticeBackground = NoticeWarningBackground;
            AlarmNoticeBorder = NoticeWarningBorder;
            AlarmNoticeForeground = NoticeWarningForeground;
            AlarmNoticeBadge = "A";
        }

        AlarmNoticeTitle = $"{FormatAlarmLevel(alarm.Level)} Alarm · {alarm.Code}";
        AlarmNoticeMessage = alarm.Message;
        AlarmNoticeTime = alarm.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss");
        IsAlarmNoticeVisible = true;
        AcknowledgeAlarmNoticeCommand.RaiseCanExecuteChanged();

        _alarmNoticeTimer.Stop();
        if (alarm.Level != AlarmLevel.Fault)
        {
            _alarmNoticeTimer.Start();
        }
    }

    /// <summary>确认弹窗对应的报警并关闭弹窗。</summary>
    private void AcknowledgeAlarmNotice()
    {
        if (_noticeAlarmId is Guid id && _authService.HasPermission(Permission.AlarmAcknowledge))
        {
            _alarmService.Acknowledge(id);
            _operationLogService.Log("Alarm", $"Alarm {AlarmNoticeTitle} acknowledged via popup.");
        }

        DismissAlarmNotice();
    }

    /// <summary>把报警级别转换为中文显示文字。</summary>
    /// <param name="level">报警级别。</param>
    /// <returns>中文级别名称。</returns>
    private static string FormatAlarmLevel(AlarmLevel level)
    {
        return level switch
        {
            AlarmLevel.Fault => "Fault",
            AlarmLevel.Warning => "Warning",
            _ => "Info"
        };
    }

    /// <summary>是否允许确认弹窗报警。</summary>
    private bool CanAcknowledgeAlarmNotice() =>
        _noticeAlarmId.HasValue && _authService.HasPermission(Permission.AlarmAcknowledge);

    /// <summary>关闭报警弹窗但不确认报警。</summary>
    private void DismissAlarmNotice()
    {
        _alarmNoticeTimer.Stop();
        IsAlarmNoticeVisible = false;
        _noticeAlarmId = null;
        AcknowledgeAlarmNoticeCommand.RaiseCanExecuteChanged();
    }

    /// <summary>非故障级报警弹窗自动关闭。</summary>
    private void OnAlarmNoticeTimerTick(object? sender, EventArgs e)
    {
        _alarmNoticeTimer.Stop();
        if (_noticeAlarmId is not null)
        {
            DismissAlarmNotice();
        }
    }

    /// <summary>
    /// 按设备状态切换状态条配色、标题、说明与图标。
    /// </summary>
    /// <param name="status">设备状态。</param>
    private void ApplyStatus(DeviceStatus status)
    {
        switch (status.State)
        {
            case DeviceRunState.Running:
                StatusBackground = RunningBackground;
                StatusBorderBrush = RunningBorder;
                StatusForeground = RunningForeground;
                StatusIndicatorBrush = RunningIndicator;
                StatusTitle = "Device Running Normally";
                StatusMessage = string.IsNullOrWhiteSpace(status.OperationStep)
                    ? "Machine is running, waiting for the next command."
                    : status.OperationStep;
                StatusIcon = "O";
                break;

            case DeviceRunState.Fault:
                StatusBackground = FaultBackground;
                StatusBorderBrush = FaultBorder;
                StatusForeground = FaultForeground;
                StatusIndicatorBrush = FaultIndicator;
                StatusTitle = "Device Fault";
                StatusMessage = string.IsNullOrWhiteSpace(status.FaultReason)
                    ? "Machine abnormality, please check alarm information."
                    : status.FaultReason;
                StatusIcon = "!";
                break;

            default:
                StatusBackground = DisconnectedBackground;
                StatusBorderBrush = DisconnectedBorder;
                StatusForeground = DisconnectedForeground;
                StatusIndicatorBrush = DisconnectedIndicator;
                StatusTitle = "Device Disconnected";
                StatusMessage = string.IsNullOrWhiteSpace(status.Message)
                    ? "Please check the PLC connection or communication settings."
                    : status.Message;
                StatusIcon = "!";
                break;
        }
    }
}
