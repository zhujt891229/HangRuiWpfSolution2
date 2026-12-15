using System.Collections.ObjectModel;
using System.Linq;
using HangRuiBendApp.Infrastructure;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class BendingNavigationViewModel : BindableBase, IDestructible
{
    private readonly IRegionManager _regionManager;
    private readonly IRegion? _contentRegion;
    private NavigationItem? _selectedItem;

    public BendingNavigationViewModel(IRegionManager regionManager)
    {
        _regionManager = regionManager;
        Items = new ObservableCollection<NavigationItem>
        {
            new("运行总览", "设备状态与实时数据", ViewNames.MachineDashboard, "运"),
            new("弯管参数", "管件参数与轨迹点矫正", ViewNames.ProcessParameters, "管"),
            new("配方管理", "圆管配方与工序编辑", ViewNames.RecipeManagement, "配"),
            new("3D 视图", "圆管折弯成形实时展示", ViewNames.BendSimulation, "3D"),
            new("手动控制", "点动与夹紧控制", ViewNames.ManualControl, "手"),
            new("报警列表", "当前与历史报警", ViewNames.AlarmList, "警"),
            new("通信诊断", "点位监视与连接诊断", ViewNames.CommunicationDiagnostics, "通"),
            new("主页", "设备概览与快捷入口", ViewNames.Home, "主"),
            new("弯曲调试", "弯曲过程调试", ViewNames.BendDebug, "调"),
            new("速度设置", "各轴速度参数", ViewNames.SpeedSettings, "速"),
            new("测量界面", "尺寸测量与修正", ViewNames.Measurement, "测"),
            new("系统设置", "语言、权限与日志", ViewNames.SystemSettings, "系"),
            new("功率监测", "伺服负载与能耗", ViewNames.PowerMonitor, "功"),
            new("使能", "伺服与循环使能", ViewNames.Enable, "使")
        };
        NavigateCommand = new DelegateCommand<NavigationItem?>(Navigate);

        if (_regionManager.Regions.ContainsRegionWithName(RegionNames.Content))
        {
            _contentRegion = _regionManager.Regions[RegionNames.Content];
            _contentRegion.NavigationService.Navigated += OnContentNavigated;
        }

        SetSelected(ViewNames.Home);
    }

    public ObservableCollection<NavigationItem> Items { get; }

    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public DelegateCommand<NavigationItem?> NavigateCommand { get; }

    public void Destroy()
    {
        if (_contentRegion is not null)
        {
            _contentRegion.NavigationService.Navigated -= OnContentNavigated;
        }
    }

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

    private void OnContentNavigated(object? sender, RegionNavigationEventArgs e)
    {
        var viewName = e.NavigationContext.Parameters.TryGetValue("functionKey", out string? key)
                       && !string.IsNullOrWhiteSpace(key)
            ? key
            : e.Uri.OriginalString;

        SetSelected(viewName);
    }

    private void SetSelected(string viewName)
    {
        foreach (var item in Items)
        {
            item.IsSelected = string.Equals(item.ViewName, viewName, StringComparison.OrdinalIgnoreCase);
        }

        SelectedItem = Items.FirstOrDefault(item => item.IsSelected);
    }
}
