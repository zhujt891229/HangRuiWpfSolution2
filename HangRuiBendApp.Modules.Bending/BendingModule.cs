using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Modules.Bending.ViewModels;
using HangRuiBendApp.Modules.Bending.Views;
using HangRuiBendApp.Visualization.ViewModels;
using HangRuiBendApp.Visualization.Views;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending;

/// <summary>
/// 折弯功能模块：注册各功能页面的导航映射，并初始化导航区域。
/// </summary>
public sealed class BendingModule : IModule
{
    /// <summary>Prism 区域管理器，用于注册视图与发起导航。</summary>
    private readonly IRegionManager _regionManager;

    /// <summary>
    /// 创建模块并保存区域管理器。
    /// </summary>
    /// <param name="regionManager">Prism 区域管理器。</param>
    public BendingModule(IRegionManager regionManager)
    {
        _regionManager = regionManager;
    }

    /// <summary>
    /// 注册各功能页面与 ViewModel 的导航映射。
    /// </summary>
    /// <param name="containerRegistry">Prism 容器注册表。</param>
    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<MachineDashboardView, MachineDashboardViewModel>(ViewNames.MachineDashboard);
        containerRegistry.RegisterForNavigation<ProductionFlowView, ProductionFlowViewModel>(ViewNames.ProductionFlow);
        containerRegistry.RegisterForNavigation<ProcessParametersView, ProcessParametersViewModel>(ViewNames.ProcessParameters);
        containerRegistry.RegisterForNavigation<RecipeManagementView, RecipeManagementViewModel>(ViewNames.RecipeManagement);
        containerRegistry.RegisterForNavigation<ManualControlView, ManualControlViewModel>(ViewNames.ManualControl);
        containerRegistry.RegisterForNavigation<AlarmListView, AlarmListViewModel>(ViewNames.AlarmList);
        containerRegistry.RegisterForNavigation<SystemSettingsView, SystemSettingsViewModel>(ViewNames.SystemSettings);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.PowerMonitor);
        containerRegistry.RegisterForNavigation<CommunicationDiagnosticsView, CommunicationDiagnosticsViewModel>(ViewNames.CommunicationDiagnostics);
        containerRegistry.RegisterForNavigation<BendSimulationView, BendSimulationViewModel>(ViewNames.BendSimulation);
        containerRegistry.RegisterForNavigation<IoMonitorView, IoMonitorViewModel>(ViewNames.IoMonitor);
        containerRegistry.RegisterForNavigation<AxisMonitorView, AxisMonitorViewModel>(ViewNames.AxisMonitor);
        containerRegistry.RegisterForNavigation<AlarmCenterView, AlarmCenterViewModel>(ViewNames.AlarmCenter);
        containerRegistry.RegisterForNavigation<TrendViewerView, TrendViewerViewModel>(ViewNames.TrendViewer);
        containerRegistry.RegisterForNavigation<SubsystemMonitorView, SubsystemMonitorViewModel>(ViewNames.SubsystemMonitor);
        containerRegistry.RegisterForNavigation<ReportCenterView, ReportCenterViewModel>(ViewNames.ReportCenter);
        containerRegistry.RegisterForNavigation<UserManagementView, UserManagementViewModel>(ViewNames.UserManagement);
        containerRegistry.RegisterForNavigation<AlarmStatisticsView, AlarmStatisticsViewModel>(ViewNames.AlarmStatistics);
        containerRegistry.RegisterForNavigation<LogManagementView, LogManagementViewModel>(ViewNames.LogManagement);
    }

    /// <summary>
    /// 模块初始化：注册导航区域视图，并默认跳转到设备总览页。
    /// </summary>
    /// <param name="containerProvider">Prism 容器提供器。</param>
    public void OnInitialized(IContainerProvider containerProvider)
    {
        _regionManager.RegisterViewWithRegion(RegionNames.Navigation, typeof(RemoteControlView));
        _regionManager.RegisterViewWithRegion(RegionNames.NavigationBar, typeof(BendingNavigationView));
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.MachineDashboard);
    }
}
