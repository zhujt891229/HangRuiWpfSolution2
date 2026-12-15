using System.Windows.Media;
using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;

namespace HangRuiBendApp.ViewModels;

public sealed class MainWindowViewModel : BindableBase, IDestructible
{
    private static readonly Brush DisconnectedBackground = new SolidColorBrush(Color.FromRgb(254, 249, 195));
    private static readonly Brush DisconnectedBorder = new SolidColorBrush(Color.FromRgb(253, 224, 71));
    private static readonly Brush DisconnectedForeground = new SolidColorBrush(Color.FromRgb(133, 77, 14));
    private static readonly Brush DisconnectedIndicator = new SolidColorBrush(Color.FromRgb(250, 204, 21));

    private static readonly Brush RunningBackground = new SolidColorBrush(Color.FromRgb(220, 252, 231));
    private static readonly Brush RunningBorder = new SolidColorBrush(Color.FromRgb(134, 239, 172));
    private static readonly Brush RunningForeground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
    private static readonly Brush RunningIndicator = new SolidColorBrush(Color.FromRgb(34, 197, 94));

    private static readonly Brush FaultBackground = new SolidColorBrush(Color.FromRgb(254, 226, 226));
    private static readonly Brush FaultBorder = new SolidColorBrush(Color.FromRgb(252, 165, 165));
    private static readonly Brush FaultForeground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
    private static readonly Brush FaultIndicator = new SolidColorBrush(Color.FromRgb(239, 68, 68));

    private readonly IEventAggregator _eventAggregator;
    private readonly IAuthService _authService;
    private readonly ILoginDialogService _loginDialogService;
    private readonly IOperationLogService _operationLogService;
    private readonly SubscriptionToken _statusToken;
    private Brush _statusBackground = DisconnectedBackground;
    private Brush _statusBorderBrush = DisconnectedBorder;
    private Brush _statusForeground = DisconnectedForeground;
    private Brush _statusIndicatorBrush = DisconnectedIndicator;
    private string _statusTitle = "设备未连接";
    private string _statusMessage = "请检查 PLC 连接或通信设置。";
    private string _statusIcon = "!";

    public MainWindowViewModel(
        IEventAggregator eventAggregator,
        IDeviceStatusService deviceStatusService,
        IAuthService authService,
        ILoginDialogService loginDialogService,
        IOperationLogService operationLogService)
    {
        _eventAggregator = eventAggregator;
        _authService = authService;
        _loginDialogService = loginDialogService;
        _operationLogService = operationLogService;

        LoginCommand = new DelegateCommand(Login);
        LogoutCommand = new DelegateCommand(Logout, () => _authService.IsLoggedIn);

        ApplyStatus(deviceStatusService.GetCurrent());
        _statusToken = eventAggregator.GetEvent<DeviceStatusChangedEvent>()
            .Subscribe(ApplyStatus, ThreadOption.UIThread, false);
        _authService.AuthChanged += OnAuthChanged;
    }

    public DelegateCommand LoginCommand { get; }

    public DelegateCommand LogoutCommand { get; }

    public string CurrentUserName => _authService.CurrentUser?.DisplayName ?? "----";

    public string CurrentUserRole => _authService.CurrentUser?.Role.ToString() ?? "--";

    public bool IsLoggedIn => _authService.IsLoggedIn;

    public Brush StatusBackground
    {
        get => _statusBackground;
        set => SetProperty(ref _statusBackground, value);
    }

    public Brush StatusBorderBrush
    {
        get => _statusBorderBrush;
        set => SetProperty(ref _statusBorderBrush, value);
    }

    public Brush StatusForeground
    {
        get => _statusForeground;
        set => SetProperty(ref _statusForeground, value);
    }

    public Brush StatusIndicatorBrush
    {
        get => _statusIndicatorBrush;
        set => SetProperty(ref _statusIndicatorBrush, value);
    }

    public string StatusTitle
    {
        get => _statusTitle;
        set => SetProperty(ref _statusTitle, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string StatusIcon
    {
        get => _statusIcon;
        set => SetProperty(ref _statusIcon, value);
    }

    public void Destroy()
    {
        _eventAggregator.GetEvent<DeviceStatusChangedEvent>().Unsubscribe(_statusToken);
        _authService.AuthChanged -= OnAuthChanged;
    }

    private void Login()
    {
        if (_loginDialogService.ShowLogin())
        {
            _operationLogService.Log("权限", $"用户 {CurrentUserName} 登录成功。");
        }
    }

    private void Logout()
    {
        var userName = CurrentUserName;
        _authService.Logout();
        _operationLogService.Log("权限", $"用户 {userName} 注销。");
    }

    private void OnAuthChanged(object? sender, EventArgs e)
    {
        RaisePropertyChanged(nameof(CurrentUserName));
        RaisePropertyChanged(nameof(CurrentUserRole));
        RaisePropertyChanged(nameof(IsLoggedIn));
        LogoutCommand.RaiseCanExecuteChanged();
    }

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
