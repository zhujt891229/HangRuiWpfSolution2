using System.Collections.ObjectModel;
using System.Linq;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class FunctionPageViewModel : BindableBase, INavigationAware
{
    private readonly ITubeProgramService _programService;
    private readonly IMachineService _machineService;
    private readonly IRegionManager _regionManager;
    private string _functionKey = ViewNames.SystemSettings;
    private string _title = "系统设置";
    private string _subtitle = string.Empty;
    private string _statusMessage = "参数未应用。";

    public FunctionPageViewModel(
        ITubeProgramService programService,
        IMachineService machineService,
        IRegionManager regionManager)
    {
        _programService = programService;
        _machineService = machineService;
        _regionManager = regionManager;

        Metrics = new ObservableCollection<FunctionMetric>();
        Parameters = new ObservableCollection<FunctionParameter>();
        StatusItems = new ObservableCollection<FunctionMetric>();

        ApplyCommand = new DelegateCommand(Apply);
        ResetCommand = new DelegateCommand(Reset);
        HomeCommand = new DelegateCommand(GoHome);

        ApplyPreset(ViewNames.SystemSettings);
    }

    public ObservableCollection<FunctionMetric> Metrics { get; }

    public ObservableCollection<FunctionParameter> Parameters { get; }

    public ObservableCollection<FunctionMetric> StatusItems { get; }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Subtitle
    {
        get => _subtitle;
        set => SetProperty(ref _subtitle, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public DelegateCommand ApplyCommand { get; }

    public DelegateCommand ResetCommand { get; }

    public DelegateCommand HomeCommand { get; }

    public bool IsNavigationTarget(NavigationContext navigationContext)
    {
        return true;
    }

    public void OnNavigatedFrom(NavigationContext navigationContext)
    {
    }

    public void OnNavigatedTo(NavigationContext navigationContext)
    {
        if (navigationContext.Parameters.TryGetValue("functionKey", out string? key)
            && !string.IsNullOrWhiteSpace(key))
        {
            ApplyPreset(key);
        }
    }

    private void ApplyPreset(string key)
    {
        _functionKey = key;
        Metrics.Clear();
        Parameters.Clear();
        StatusItems.Clear();

        switch (key)
        {
            case ViewNames.ManualControl:
                BuildManualControl();
                break;
            case ViewNames.AlarmList:
                BuildAlarmList();
                break;
            case ViewNames.PowerMonitor:
                BuildPowerMonitor();
                break;
            default:
                BuildSystemSettings();
                break;
        }

        StatusMessage = $"已打开{Title}，当前显示模拟数据。";
    }

    private void BuildManualControl()
    {
        SetHeader("手动控制", "滑块、送料与夹紧点动控制");
        AddMetric("滑块位置", "0.0 mm");
        AddMetric("送料位置", "0.0 mm");
        AddMetric("夹紧状态", "松开");
        AddMetric("使能状态", "未使能");

        AddParameter("滑块点动", 10, 50, "mm");
        AddParameter("送料点动", 20, 100, "mm");
        AddParameter("夹紧压力", 0, 20, "MPa");
        AddParameter("低速比例", 20, 100, "%");

        AddStatus("操作模式", "手动");
        AddStatus("安全门", "关闭");
        AddStatus("急停", "未按下");
        AddStatus("提示", "请先开启使能");
    }

    private void BuildAlarmList()
    {
        SetHeader("报警列表", "当前报警与历史报警查询");
        AddMetric("当前报警", "0");
        AddMetric("历史报警", "12");
        AddMetric("最高等级", "正常");
        AddMetric("最近时间", "--");

        AddParameter("报警阈值", 1, 3, "级");
        AddParameter("显示条数", 50, 200, "条");
        AddParameter("声音提示", 1, 1, "");
        AddParameter("自动确认", 0, 1, "");

        AddStatus("列表状态", "无活动报警");
        AddStatus("确认人", "--");
        AddStatus("日志保存", "启用");
        AddStatus("导出", "未执行");
    }

    private void BuildSystemSettings()
    {
        SetHeader("系统设置", "语言、单位、权限与日志");
        AddMetric("语言", "中文");
        AddMetric("单位", "mm / °");
        AddMetric("用户", "操作员");
        AddMetric("权限", "二级");

        AddParameter("屏幕亮度", 80, 100, "%");
        AddParameter("声音音量", 60, 100, "%");
        AddParameter("自动保存", 1, 1, "");
        AddParameter("日志等级", 2, 4, "级");

        AddStatus("软件版本", "1.0.0");
        AddStatus("运行时", ".NET 10");
        AddStatus("框架", "Prism + DryIoc");
        AddStatus("连接方式", "模拟");
    }

    private void BuildPowerMonitor()
    {
        SetHeader("功率监测", "主轴功率、伺服负载与能耗");
        AddMetric("主轴功率", "0.0 kW");
        AddMetric("伺服负载", "12%");
        AddMetric("母线电压", "380 V");
        AddMetric("累计能耗", "0.00 kWh");

        AddParameter("采样周期", 100, 1000, "ms");
        AddParameter("告警阈值", 80, 100, "%");
        AddParameter("记录时长", 10, 60, "min");
        AddParameter("刷新频率", 2, 10, "Hz");

        AddStatus("监测状态", "运行中");
        AddStatus("数据来源", "模拟");
        AddStatus("峰值功率", "0.0 kW");
        AddStatus("告警", "无");
    }

    private void SetHeader(string title, string subtitle)
    {
        Title = title;
        Subtitle = subtitle;
    }

    private void AddMetric(string label, string value)
    {
        Metrics.Add(new FunctionMetric(label, value));
    }

    private void AddParameter(string label, double value, double maximum, string unit)
    {
        Parameters.Add(new FunctionParameter(label, value, maximum, unit));
    }

    private void AddStatus(string label, string value)
    {
        StatusItems.Add(new FunctionMetric(label, value));
    }

    private void Apply()
    {
        var values = Parameters.Select(parameter => $"{parameter.Label} {parameter.Value:F1}{parameter.Unit}");
        StatusMessage = $"已应用{Title}参数：{string.Join("，", values)}（模拟）。";
    }

    private void Reset()
    {
        ApplyPreset(_functionKey);
        StatusMessage = $"{Title}参数已复位。";
    }

    private void GoHome()
    {
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.MachineDashboard);
    }
}
