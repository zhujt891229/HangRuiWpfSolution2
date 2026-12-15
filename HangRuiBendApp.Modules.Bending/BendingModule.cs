using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Modules.Bending.ViewModels;
using HangRuiBendApp.Modules.Bending.Views;
using HangRuiBendApp.Visualization.ViewModels;
using HangRuiBendApp.Visualization.Views;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending;

public sealed class BendingModule : IModule
{
    private readonly IRegionManager _regionManager;

    public BendingModule(IRegionManager regionManager)
    {
        _regionManager = regionManager;
    }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<MachineDashboardView, MachineDashboardViewModel>(ViewNames.MachineDashboard);
        containerRegistry.RegisterForNavigation<ProcessParametersView, ProcessParametersViewModel>(ViewNames.ProcessParameters);
        containerRegistry.RegisterForNavigation<RecipeManagementView, RecipeManagementViewModel>(ViewNames.RecipeManagement);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.Home);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.BendDebug);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.SpeedSettings);
        containerRegistry.RegisterForNavigation<ManualControlView, ManualControlViewModel>(ViewNames.ManualControl);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.Measurement);
        containerRegistry.RegisterForNavigation<AlarmListView, AlarmListViewModel>(ViewNames.AlarmList);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.SystemSettings);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.PowerMonitor);
        containerRegistry.RegisterForNavigation<FunctionPageView, FunctionPageViewModel>(ViewNames.Enable);
        containerRegistry.RegisterForNavigation<CommunicationDiagnosticsView, CommunicationDiagnosticsViewModel>(ViewNames.CommunicationDiagnostics);
        containerRegistry.RegisterForNavigation<BendSimulationView, BendSimulationViewModel>(ViewNames.BendSimulation);
    }

    public void OnInitialized(IContainerProvider containerProvider)
    {
        _regionManager.RegisterViewWithRegion(RegionNames.Navigation, typeof(BendingNavigationView));
        var parameters = new Prism.Navigation.NavigationParameters
        {
            { "functionKey", ViewNames.Home }
        };
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.Home, parameters);
    }
}
