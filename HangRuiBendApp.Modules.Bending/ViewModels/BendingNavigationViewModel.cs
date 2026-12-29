using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 导航 ViewModel：维护顶部导航项列表，并负责在内容区域之间切换页面。
/// 未登录时导航项仍可见，但点击会要求登录；登录后按角色隐藏受限页面。
/// </summary>
public sealed class BendingNavigationViewModel : BindableBase, IDestructible
{
    /// <summary>全部导航项定义，不受角色过滤。</summary>
    private static readonly IReadOnlyList<NavigationItem> AllItems = new[]
    {
        new NavigationItem("Overview", "Device status and real-time data", ViewNames.MachineDashboard, "O"),
        new NavigationItem("Production Flow", "Loading-to-unloading status and cycle time", ViewNames.ProductionFlow, "F"),
        new NavigationItem("Tube Parameters", "Tube parameters and path point calibration", ViewNames.ProcessParameters, "T"),
        new NavigationItem("Part Settings", "Tube recipe and process editing", ViewNames.RecipeManagement, "Pt"),
        new NavigationItem("3D View", "Real-time tube bending visualization", ViewNames.BendSimulation, "3D"),
        new NavigationItem("Manual Control", "Jog and clamping control", ViewNames.ManualControl, "M"),
        new NavigationItem("IO Monitor", "Full point monitoring by group", ViewNames.IoMonitor, "IO"),
        new NavigationItem("Axis Status", "Servo axis position and speed", ViewNames.AxisMonitor, "Ax"),
        new NavigationItem("Alarm Center", "Real-time alarms, history and statistics", ViewNames.AlarmCenter, "Al"),
        new NavigationItem("History Trend", "Point history curves and playback", ViewNames.TrendViewer, "Tr"),
        new NavigationItem("Subsystem Monitor", "Feeding / Bending / Measuring / Platform", ViewNames.SubsystemMonitor, "S"),
        new NavigationItem("Report Center", "Alarm and history report export", ViewNames.ReportCenter, "Rp"),
        new NavigationItem("User Management", "Accounts, roles and enabled status", ViewNames.UserManagement, "U"),
        new NavigationItem("Log Management", "Operation log query and cleanup", ViewNames.LogManagement, "L"),
        new NavigationItem("Communication Diagnostics", "Point monitoring and connection diagnostics", ViewNames.CommunicationDiagnostics, "D"),
        new NavigationItem("System Settings", "Language and connection settings", ViewNames.SystemSettings, "Se"),
        new NavigationItem("Power Monitoring", "Servo load and energy consumption", ViewNames.PowerMonitor, "P")
    };

    /// <summary>Prism 区域管理器，用于发起导航。</summary>
    private readonly IRegionManager _regionManager;

    /// <summary>认证服务，用于判断当前登录状态与角色。</summary>
    private readonly IAuthService _authService;

    /// <summary>登录对话框服务，用于未登录点击时提示登录。</summary>
    private readonly ILoginDialogService _loginDialogService;

    /// <summary>操作日志服务，用于记录登录行为。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>主内容区域，用于监听导航完成事件。</summary>
    private readonly IRegion? _contentRegion;

    /// <summary>当前选中的导航项。</summary>
    private NavigationItem? _selectedItem;

    /// <summary>当前内容区域显示的页面名称。</summary>
    private string _currentViewName = ViewNames.MachineDashboard;

    /// <summary>
    /// 创建 ViewModel、构建导航项并默认选中设备总览页。
    /// </summary>
    /// <param name="regionManager">Prism 区域管理器。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="loginDialogService">登录对话框服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    public BendingNavigationViewModel(
        IRegionManager regionManager,
        IAuthService authService,
        ILoginDialogService loginDialogService,
        IOperationLogService operationLogService)
    {
        _regionManager = regionManager;
        _authService = authService;
        _loginDialogService = loginDialogService;
        _operationLogService = operationLogService;

        Items = new ObservableCollection<NavigationItem>();
        NavigateCommand = new DelegateCommand<NavigationItem?>(Navigate);

        if (_regionManager.Regions.ContainsRegionWithName(RegionNames.Content))
        {
            _contentRegion = _regionManager.Regions[RegionNames.Content];
            _contentRegion.NavigationService.Navigated += OnContentNavigated;
        }

        _authService.AuthChanged += OnAuthChanged;
        ApplyRoleFilter();
        SetSelected(ViewNames.MachineDashboard);
    }

    /// <summary>当前角色可见的导航项集合。</summary>
    public ObservableCollection<NavigationItem> Items { get; }

    /// <summary>当前选中的导航项。</summary>
    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    /// <summary>执行页面跳转的命令。</summary>
    public DelegateCommand<NavigationItem?> NavigateCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        if (_contentRegion is not null)
        {
            _contentRegion.NavigationService.Navigated -= OnContentNavigated;
        }

        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>
    /// 跳转到选中的导航项对应页面。
    /// </summary>
    /// <param name="item">被选中的导航项。</param>
    private void Navigate(NavigationItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (!_authService.IsLoggedIn)
        {
            ShowLoginPrompt();
            return;
        }

        if (!IsViewVisible(item.ViewName))
        {
            MessageBox.Show(
                LocalizationManager.Translate("Your current role does not have access to this page."),
                LocalizationManager.Translate("Permission Notice"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        RequestNavigate(item.ViewName);
    }

    /// <summary>
    /// 发起页面导航并记录当前页面。
    /// </summary>
    /// <param name="viewName">目标视图名称。</param>
    private void RequestNavigate(string viewName)
    {
        _currentViewName = viewName;
        SetSelected(viewName);
        var parameters = new NavigationParameters
        {
            { "functionKey", viewName }
        };
        _regionManager.RequestNavigate(RegionNames.Content, viewName, parameters);
    }

    /// <summary>
    /// 内容区域导航完成回调：同步高亮当前导航项，并拦截无权访问的页面。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">导航事件参数。</param>
    private void OnContentNavigated(object? sender, RegionNavigationEventArgs e)
    {
        var viewName = e.NavigationContext.Parameters.TryGetValue("functionKey", out string? key)
                       && !string.IsNullOrWhiteSpace(key)
            ? key
            : e.Uri.OriginalString;

        _currentViewName = viewName;

        if (_authService.CurrentUser is not null && !IsViewVisible(viewName))
        {
            RequestNavigate(ViewNames.MachineDashboard);
            _operationLogService.Log("Permission", $"Blocked current role from accessing page: {viewName}.", "Warning");
            return;
        }

        SetSelected(viewName);
    }

    /// <summary>
    /// 按当前登录角色过滤导航项。
    /// </summary>
    private void ApplyRoleFilter()
    {
        var selectedView = _selectedItem?.ViewName ?? _currentViewName;
        Items.Clear();

        foreach (var item in AllItems.Where(item => IsViewVisible(item.ViewName)))
        {
            Items.Add(item);
        }

        if (!Items.Any(item => string.Equals(item.ViewName, selectedView, StringComparison.OrdinalIgnoreCase)))
        {
            RequestNavigate(ViewNames.MachineDashboard);
        }
        else
        {
            SetSelected(selectedView);
        }

        Application.Current?.Dispatcher.BeginInvoke(new Action(LocalizationManager.Refresh));
    }

    /// <summary>
    /// 判断当前角色是否可以看到指定页面。
    /// 未登录时保留全部导航项，点击时统一提示登录。
    /// </summary>
    /// <param name="viewName">视图名称。</param>
    /// <returns>允许显示返回 true。</returns>
    private bool IsViewVisible(string viewName)
    {
        return PermissionPolicy.CanSeeNavigationItem(_authService.CurrentUser?.Role, viewName);
    }

    /// <summary>
    /// 登录状态变化后刷新导航项。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(ApplyRoleFilter);
    }

    /// <summary>
    /// 显示登录提示并打开登录窗口。
    /// </summary>
    private void ShowLoginPrompt()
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
    }

    /// <summary>
    /// 按视图名称设置选中状态。
    /// </summary>
    /// <param name="viewName">视图名称。</param>
    private void SetSelected(string viewName)
    {
        foreach (var item in Items)
        {
            item.IsSelected = string.Equals(item.ViewName, viewName, StringComparison.OrdinalIgnoreCase);
        }

        SelectedItem = Items.FirstOrDefault(item => item.IsSelected);
    }
}
