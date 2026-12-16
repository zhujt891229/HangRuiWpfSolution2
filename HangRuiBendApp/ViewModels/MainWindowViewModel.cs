using System.Windows.Media;
using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;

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

    /// <summary>设备状态事件的订阅令牌，销毁时用于退订。</summary>
    private readonly SubscriptionToken _statusToken;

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
    private string _statusTitle = "设备未连接";

    /// <summary>状态条说明文字。</summary>
    private string _statusMessage = "请检查 PLC 连接或通信设置。";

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
    public MainWindowViewModel(
        IEventAggregator eventAggregator,
        IDeviceStatusService deviceStatusService,
        IAuthService authService,
        ILoginDialogService loginDialogService,
        IMoldRadiusDialogService moldRadiusDialogService,
        IOperationLogService operationLogService)
    {
        _eventAggregator = eventAggregator;
        _authService = authService;
        _loginDialogService = loginDialogService;
        _moldRadiusDialogService = moldRadiusDialogService;
        _operationLogService = operationLogService;
        BendModes = new[] { "推弯", "拉弯" };

        LoginCommand = new DelegateCommand(Login);
        LogoutCommand = new DelegateCommand(Logout, () => _authService.IsLoggedIn);

        ApplyStatus(deviceStatusService.GetCurrent());
        _statusToken = eventAggregator.GetEvent<DeviceStatusChangedEvent>()
            .Subscribe(ApplyStatus, ThreadOption.UIThread, false);
        _authService.AuthChanged += OnAuthChanged;
    }

    /// <summary>登录命令：弹出登录对话框并记录登录日志。</summary>
    public DelegateCommand LoginCommand { get; }

    /// <summary>注销命令：仅在已登录时可用。</summary>
    public DelegateCommand LogoutCommand { get; }

    /// <summary>可选弯管模式列表（推弯、拉弯）。</summary>
    public string[] BendModes { get; }

    /// <summary>当前选中的弯管模式。</summary>
    public string? SelectedBendMode
    {
        get => _selectedBendMode;
        set => SetProperty(ref _selectedBendMode, value);
    }

    /// <summary>
    /// 应用弯管模式：选择“推弯”时提示录入弯模半径，“拉弯”时半径置零。
    /// </summary>
    /// <param name="mode">弯管模式名称。</param>
    public void ApplyBendMode(string? mode)
    {
        SelectedBendMode = mode;

        if (string.Equals(mode, "推弯", StringComparison.Ordinal))
        {
            PromptMoldRadius();
        }
        else if (string.Equals(mode, "拉弯", StringComparison.Ordinal))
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
            _operationLogService.Log("权限", $"用户 {CurrentUserName} 登录成功。");
        }
    }

    /// <summary>执行注销：退出登录并记录日志。</summary>
    private void Logout()
    {
        var userName = CurrentUserName;
        _authService.Logout();
        _operationLogService.Log("权限", $"用户 {userName} 注销。");
    }

    /// <summary>登录状态变化回调：刷新用户信息显示与命令可用状态。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        RaisePropertyChanged(nameof(CurrentUserName));
        RaisePropertyChanged(nameof(CurrentUserRole));
        RaisePropertyChanged(nameof(IsLoggedIn));
        LogoutCommand.RaiseCanExecuteChanged();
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
                StatusTitle = "设备正常运行";
                StatusMessage = string.IsNullOrWhiteSpace(status.OperationStep)
                    ? "设备运行中，等待下一步指令。"
                    : status.OperationStep;
                StatusIcon = "运";
                break;

            case DeviceRunState.Fault:
                StatusBackground = FaultBackground;
                StatusBorderBrush = FaultBorder;
                StatusForeground = FaultForeground;
                StatusIndicatorBrush = FaultIndicator;
                StatusTitle = "设备故障";
                StatusMessage = string.IsNullOrWhiteSpace(status.FaultReason)
                    ? "设备异常，请检查报警信息。"
                    : status.FaultReason;
                StatusIcon = "!";
                break;

            default:
                StatusBackground = DisconnectedBackground;
                StatusBorderBrush = DisconnectedBorder;
                StatusForeground = DisconnectedForeground;
                StatusIndicatorBrush = DisconnectedIndicator;
                StatusTitle = "设备未连接";
                StatusMessage = string.IsNullOrWhiteSpace(status.Message)
                    ? "请检查 PLC 连接或通信设置。"
                    : status.Message;
                StatusIcon = "!";
                break;
        }
    }
}
