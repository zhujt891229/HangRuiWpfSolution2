using System.Collections.ObjectModel;
using System.Linq;
using HangRuiBendApp.Infrastructure;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 导航 ViewModel：维护顶部导航项列表，并负责在内容区域之间切换页面。
/// </summary>
public sealed class BendingNavigationViewModel : BindableBase, IDestructible
{
    /// <summary>Prism 区域管理器，用于发起导航。</summary>
    private readonly IRegionManager _regionManager;

    /// <summary>主内容区域，用于监听导航完成事件。</summary>
    private readonly IRegion? _contentRegion;

    /// <summary>当前选中的导航项。</summary>
    private NavigationItem? _selectedItem;

    /// <summary>
    /// 创建 ViewModel、构建导航项并默认选中设备总览页。
    /// </summary>
    /// <param name="regionManager">Prism 区域管理器。</param>
    public BendingNavigationViewModel(IRegionManager regionManager)
    {
        _regionManager = regionManager;
        Items = new ObservableCollection<NavigationItem>
        {
            new("运行总览", "设备状态与实时数据", ViewNames.MachineDashboard, "运"),
            new("生产流程", "上料至下料工序状态与节拍", ViewNames.ProductionFlow, "流"),
            new("弯管参数", "管件参数与轨迹点矫正", ViewNames.ProcessParameters, "管"),
            new("配方管理", "圆管配方与工序编辑", ViewNames.RecipeManagement, "配"),
            new("3D 视图", "圆管折弯成形实时展示", ViewNames.BendSimulation, "3D"),
            new("手动控制", "点动与夹紧控制", ViewNames.ManualControl, "手"),
            new("报警列表", "当前与历史报警", ViewNames.AlarmList, "警"),
            new("IO 监控", "全量点位分组监控", ViewNames.IoMonitor, "IO"),
            new("轴状态", "伺服轴位置与速度", ViewNames.AxisMonitor, "轴"),
            new("报警中心", "实时报警与历史查询", ViewNames.AlarmCenter, "报"),
            new("报警统计", "频次、MTTR 与 MTBF", ViewNames.AlarmStatistics, "统"),
            new("历史趋势", "点位历史曲线与回放", ViewNames.TrendViewer, "趋"),
            new("分系统监控", "上料/弯曲/测量/平台", ViewNames.SubsystemMonitor, "分"),
            new("报表中心", "报警与历史报表导出", ViewNames.ReportCenter, "表"),
            new("用户管理", "账户、角色与启用状态", ViewNames.UserManagement, "用"),
            new("通信诊断", "点位监视与连接诊断", ViewNames.CommunicationDiagnostics, "通"),
            new("系统设置", "语言、权限与日志", ViewNames.SystemSettings, "系"),
            new("功率监测", "伺服负载与能耗", ViewNames.PowerMonitor, "功")
        };
        NavigateCommand = new DelegateCommand<NavigationItem?>(Navigate);

        if (_regionManager.Regions.ContainsRegionWithName(RegionNames.Content))
        {
            _contentRegion = _regionManager.Regions[RegionNames.Content];
            _contentRegion.NavigationService.Navigated += OnContentNavigated;
        }

        SetSelected(ViewNames.MachineDashboard);
    }

    /// <summary>导航项集合，供导航控件绑定。</summary>
    public ObservableCollection<NavigationItem> Items { get; }

    /// <summary>当前选中的导航项。</summary>
    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    /// <summary>执行页面跳转的命令。</summary>
    public DelegateCommand<NavigationItem?> NavigateCommand { get; }

    /// <summary>页面销毁时解除导航事件订阅。</summary>
    public void Destroy()
    {
        if (_contentRegion is not null)
        {
            _contentRegion.NavigationService.Navigated -= OnContentNavigated;
        }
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

        SetSelected(item.ViewName);
        var parameters = new NavigationParameters
        {
            { "functionKey", item.ViewName }
        };
        _regionManager.RequestNavigate(RegionNames.Content, item.ViewName, parameters);
    }

    /// <summary>
    /// 内容区域导航完成回调：同步高亮当前导航项。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">导航事件参数。</param>
    private void OnContentNavigated(object? sender, RegionNavigationEventArgs e)
    {
        var viewName = e.NavigationContext.Parameters.TryGetValue("functionKey", out string? key)
                       && !string.IsNullOrWhiteSpace(key)
            ? key
            : e.Uri.OriginalString;

        SetSelected(viewName);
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
