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
    /// <summary>仅管理员可访问的页面。</summary>
    private static readonly HashSet<string> AdministratorOnlyViews = new(StringComparer.OrdinalIgnoreCase)
    {
        ViewNames.SystemSettings,
        ViewNames.UserManagement
    };

    /// <summary>工程师和管理员可访问的页面。</summary>
    private static readonly HashSet<string> EngineerViews = new(StringComparer.OrdinalIgnoreCase)
    {
        ViewNames.RecipeManagement
    };

    /// <summary>全部导航项定义，不受角色过滤。</summary>
    private static readonly IReadOnlyList<NavigationItem> AllItems = new[]
    {
        new NavigationItem("运行总览", "设备状态与实时数据", ViewNames.MachineDashboard, "运"),
        new NavigationItem("生产流程", "上料至下料工序状态与节拍", ViewNames.ProductionFlow, "流"),
        new NavigationItem("弯管参数", "管件参数与轨迹点矫正", ViewNames.ProcessParameters, "管"),
        new NavigationItem("配方管理", "圆管配方与工序编辑", ViewNames.RecipeManagement, "配"),
        new NavigationItem("3D 视图", "圆管折弯成形实时展示", ViewNames.BendSimulation, "3D"),
        new NavigationItem("手动控制", "点动与夹紧控制", ViewNames.ManualControl, "手"),
        new NavigationItem("报警列表", "当前与历史报警", ViewNames.AlarmList, "警"),
        new NavigationItem("IO 监控", "全量点位分组监控", ViewNames.IoMonitor, "IO"),
        new NavigationItem("轴状态", "伺服轴位置与速度", ViewNames.AxisMonitor, "轴"),
        new NavigationItem("报警中心", "实时报警与历史查询", ViewNames.AlarmCenter, "报"),
        new NavigationItem("报警统计", "频次、MTTR 与 MTBF", ViewNames.AlarmStatistics, "统"),
        new NavigationItem("历史趋势", "点位历史曲线与回放", ViewNames.TrendViewer, "趋"),
        new NavigationItem("分系统监控", "上料/弯曲/测量/平台", ViewNames.SubsystemMonitor, "分"),
        new NavigationItem("报表中心", "报警与历史报表导出", ViewNames.ReportCenter, "表"),
        new NavigationItem("用户管理", "账户、角色与启用状态", ViewNames.UserManagement, "用"),
        new NavigationItem("通信诊断", "点位监视与连接诊断", ViewNames.CommunicationDiagnostics, "通"),
        new NavigationItem("系统设置", "语言、权限与日志", ViewNames.SystemSettings, "系"),
        new NavigationItem("功率监测", "伺服负载与能耗", ViewNames.PowerMonitor, "功")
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
                LocalizationManager.Translate("当前角色无权访问该页面。"),
                LocalizationManager.Translate("权限提示"),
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
            _operationLogService.Log("权限", $"已阻止当前角色访问页面：{viewName}。", "警告");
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
        var user = _authService.CurrentUser;
        if (user is null)
        {
            return true;
        }

        if (AdministratorOnlyViews.Contains(viewName))
        {
            return user.Role == UserRole.Administrator;
        }

        if (EngineerViews.Contains(viewName))
        {
            return user.Role is UserRole.Engineer or UserRole.Administrator;
        }

        return true;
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
            LocalizationManager.Translate("请先登录后再操作。"),
            LocalizationManager.Translate("登录提示"),
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        if (_loginDialogService.ShowLogin())
        {
            _operationLogService.Log(
                "权限",
                $"用户 {_authService.CurrentUser?.DisplayName} 登录成功。");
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
