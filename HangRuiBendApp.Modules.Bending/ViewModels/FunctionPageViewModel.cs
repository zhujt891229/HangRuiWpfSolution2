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
    private string _functionKey = ViewNames.Home;
    private string _title = "主页";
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

        ApplyPreset(ViewNames.Home);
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
            case ViewNames.BendDebug:
                BuildBendDebug();
                break;
            case ViewNames.SpeedSettings:
                BuildSpeedSettings();
                break;
            case ViewNames.ManualControl:
                BuildManualControl();
                break;
            case ViewNames.Measurement:
                BuildMeasurement();
                break;
            case ViewNames.AlarmList:
                BuildAlarmList();
                break;
            case ViewNames.SystemSettings:
                BuildSystemSettings();
                break;
            case ViewNames.PowerMonitor:
                BuildPowerMonitor();
                break;
            case ViewNames.Enable:
                BuildEnable();
                break;
            default:
                BuildHome();
                break;
        }

        StatusMessage = $"已打开{Title}，当前显示模拟数据。";
    }

    private void BuildHome()
    {
        var program = _programService.GetCurrentProgram().Parameters;
        var status = _machineService.GetStatus();

        SetHeader("主页", "设备概览与快捷入口");
        AddMetric("设备状态", status.State);
        AddMetric("当前程序", $"P{program.PartNumber}");
        AddMetric("完成计数", $"{program.CompletedCount}/6");
        AddMetric("连接方式", "模拟");

        AddParameter("弯曲速度", program.BendSpeed, 100, "%");
        AddParameter("送料速度", 80, 100, "%");
        AddParameter("回退速度", 60, 100, "%");
        AddParameter("加速度", program.Acceleration, 100, "%");

        AddStatus("程序路径", program.ProgramPath);
        AddStatus("管半径", $"{program.TubeRadius:F2} mm");
        AddStatus("报警数", "0");
        AddStatus("安全阀", "正常");
    }

    private void BuildBendDebug()
    {
        var program = _programService.GetCurrentProgram().Parameters;

        SetHeader("弯曲调试", "弯曲过程调试与单次动作验证");
        AddMetric("目标弯角", $"{program.TargetAngle:F0}°");
        AddMetric("角度修正", $"{program.AngleAdjustment:F1}°");
        AddMetric("调试模式", "点动");
        AddMetric("循环状态", "停止");

        AddParameter("目标角度", program.TargetAngle, 180, "°");
        AddParameter("角度修正", program.AngleAdjustment, 10, "°");
        AddParameter("单次步进", 5, 30, "mm");
        AddParameter("保持时间", 0, 5, "s");

        AddStatus("轴状态", "就绪");
        AddStatus("当前模具", "弯曲模");
        AddStatus("CLR", "417.75 mm");
        AddStatus("上次结果", "未执行");
    }

    private void BuildSpeedSettings()
    {
        SetHeader("速度设置", "弯曲、送料及回退速度参数");
        AddMetric("弯曲速度", "100%");
        AddMetric("送料速度", "80%");
        AddMetric("回退速度", "60%");
        AddMetric("加速度", "100%");

        AddParameter("弯曲速度", 100, 100, "%");
        AddParameter("送料速度", 80, 100, "%");
        AddParameter("回退速度", 60, 100, "%");
        AddParameter("加速度", 100, 100, "%");

        AddStatus("速度上限", "100%");
        AddStatus("低速比例", "20%");
        AddStatus("急停降速", "启用");
        AddStatus("应用状态", "待应用");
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

    private void BuildMeasurement()
    {
        SetHeader("测量界面", "尺寸测量、D1/D2 与角度修正");
        AddMetric("CLR", "417.75 mm");
        AddMetric("D1", "734.9 mm");
        AddMetric("D2", "734.9 mm");
        AddMetric("角度偏差", "0.0°");

        AddParameter("D1", 734.9, 1500, "mm");
        AddParameter("D2", 734.9, 1500, "mm");
        AddParameter("两测点距离", 1000, 2000, "mm");
        AddParameter("角度修正", 0, 10, "°");

        AddStatus("测量方式", "手动输入");
        AddStatus("单位", "mm / °");
        AddStatus("修正状态", "未应用");
        AddStatus("关联程序", "P342.5");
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

    private void BuildEnable()
    {
        SetHeader("使能", "伺服、循环与自动模式使能");
        AddMetric("伺服使能", "关闭");
        AddMetric("循环使能", "关闭");
        AddMetric("安全门", "关闭");
        AddMetric("急停", "未按下");

        AddParameter("伺服使能", 0, 1, "");
        AddParameter("循环使能", 0, 1, "");
        AddParameter("自动使能", 0, 1, "");
        AddParameter("调试使能", 0, 1, "");

        AddStatus("操作提示", "请先打开伺服使能");
        AddStatus("权限检查", "通过");
        AddStatus("安全链路", "正常");
        AddStatus("下发状态", "未下发");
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
        var parameters = new NavigationParameters
        {
            { "functionKey", ViewNames.Home }
        };
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.Home, parameters);
    }
}
