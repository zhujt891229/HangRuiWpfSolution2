using System.Collections.ObjectModel;
using System.Linq;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 通用功能页 ViewModel：按功能键切换预置的指标、参数与状态项，用于系统设置、功率监测等页面。
/// </summary>
public sealed class FunctionPageViewModel : BindableBase, INavigationAware
{
    /// <summary>管件加工程序服务。</summary>
    private readonly ITubeProgramService _programService;

    /// <summary>机床服务。</summary>
    private readonly IMachineService _machineService;

    /// <summary>Prism 区域管理器，用于返回总览页。</summary>
    private readonly IRegionManager _regionManager;

    /// <summary>当前功能键，决定显示哪一套预置内容。</summary>
    private string _functionKey = ViewNames.SystemSettings;

    /// <summary>页面标题。</summary>
    private string _title = "System Settings";

    /// <summary>页面副标题。</summary>
    private string _subtitle = string.Empty;

    /// <summary>状态提示文字。</summary>
    private string _statusMessage = "Parameters not applied.";

    /// <summary>
    /// 创建 ViewModel、初始化集合与命令，并加载默认预置内容。
    /// </summary>
    /// <param name="programService">管件加工程序服务。</param>
    /// <param name="machineService">机床服务。</param>
    /// <param name="regionManager">Prism 区域管理器。</param>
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

    /// <summary>指标项集合（只读展示数据）。</summary>
    public ObservableCollection<FunctionMetric> Metrics { get; }

    /// <summary>参数项集合（可调参数）。</summary>
    public ObservableCollection<FunctionParameter> Parameters { get; }

    /// <summary>状态项集合（只读状态信息）。</summary>
    public ObservableCollection<FunctionMetric> StatusItems { get; }

    /// <summary>页面标题。</summary>
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    /// <summary>页面副标题。</summary>
    public string Subtitle
    {
        get => _subtitle;
        set => SetProperty(ref _subtitle, value);
    }

    /// <summary>状态提示文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>应用参数的命令。</summary>
    public DelegateCommand ApplyCommand { get; }

    /// <summary>复位参数的命令。</summary>
    public DelegateCommand ResetCommand { get; }

    /// <summary>返回设备总览页的命令。</summary>
    public DelegateCommand HomeCommand { get; }

    /// <summary>
    /// 判断是否允许导航到该页面（始终允许）。
    /// </summary>
    /// <param name="navigationContext">导航上下文。</param>
    /// <returns>返回 true。</returns>
    public bool IsNavigationTarget(NavigationContext navigationContext)
    {
        return true;
    }

    /// <summary>
    /// 离开页面时的回调（当前无需处理）。
    /// </summary>
    /// <param name="navigationContext">导航上下文。</param>
    public void OnNavigatedFrom(NavigationContext navigationContext)
    {
    }

    /// <summary>
    /// 导航到页面时按功能键加载对应的预置内容。
    /// </summary>
    /// <param name="navigationContext">导航上下文。</param>
    public void OnNavigatedTo(NavigationContext navigationContext)
    {
        if (navigationContext.Parameters.TryGetValue("functionKey", out string? key)
            && !string.IsNullOrWhiteSpace(key))
        {
            ApplyPreset(key);
        }
    }

    /// <summary>
    /// 按功能键重建页面内容。
    /// </summary>
    /// <param name="key">功能键（视图名称）。</param>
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

        StatusMessage = $"{Title} opened; showing simulated data.";
    }

    /// <summary>构建手动控制页的模拟内容。</summary>
    private void BuildManualControl()
    {
        SetHeader("Manual Control", "Ram, feeding and clamping jog control");
        AddMetric("Ram Position", "0.0 mm");
        AddMetric("Feed Position", "0.0 mm");
        AddMetric("Clamp State", "Unclamp");
        AddMetric("Enable State", "Disabled");

        AddParameter("Ram Jog", 10, 50, "mm");
        AddParameter("Feed Jog", 20, 100, "mm");
        AddParameter("Clamp Pressure", 0, 20, "MPa");
        AddParameter("Low Speed Ratio", 20, 100, "%");

        AddStatus("Operation Mode", "Manual");
        AddStatus("Safety Door", "Close");
        AddStatus("E-Stop", "Not Pressed");
        AddStatus("Info", "Please enable first");
    }

    /// <summary>构建报警列表页的模拟内容。</summary>
    private void BuildAlarmList()
    {
        SetHeader("Alarm List", "Current and historical alarm query");
        AddMetric("Current Alarms", "0");
        AddMetric("Historical Alarms", "12");
        AddMetric("Highest Level", "Normal");
        AddMetric("Latest Time", "--");

        AddParameter("Alarm Threshold", 1, 3, "Level");
        AddParameter("Display Limit", 50, 200, "Entries");
        AddParameter("Audible Alert", 1, 1, "");
        AddParameter("Auto Acknowledge", 0, 1, "");

        AddStatus("List Status", "No Active Alarms");
        AddStatus("Acknowledged By", "--");
        AddStatus("Log Saving", "Enable");
        AddStatus("Export", "Not Executed");
    }

    /// <summary>构建系统设置页的模拟内容。</summary>
    private void BuildSystemSettings()
    {
        SetHeader("System Settings", "Language, units, permissions and logs");
        AddMetric("Language", "Chinese");
        AddMetric("Unit", "mm / °");
        AddMetric("User", "Operator");
        AddMetric("Permission", "Level 2");

        AddParameter("Screen Brightness", 80, 100, "%");
        AddParameter("Alert Volume", 60, 100, "%");
        AddParameter("Auto Save", 1, 1, "");
        AddParameter("Log Level", 2, 4, "Level");

        AddStatus("Software Version", "1.0.0");
        AddStatus("Runtime", ".NET 10");
        AddStatus("Framework", "Prism + DryIoc");
        AddStatus("Connection Mode", "Simulation");
    }

    /// <summary>构建功率监测页的模拟内容。</summary>
    private void BuildPowerMonitor()
    {
        SetHeader("Power Monitoring", "Spindle power, servo load and energy consumption");
        AddMetric("Spindle Power", "0.0 kW");
        AddMetric("Servo Load", "12%");
        AddMetric("DC Bus Voltage", "380 V");
        AddMetric("Total Energy", "0.00 kWh");

        AddParameter("Sampling Period", 100, 1000, "ms");
        AddParameter("Alarm Threshold", 80, 100, "%");
        AddParameter("Recording Duration", 10, 60, "min");
        AddParameter("Refresh Rate", 2, 10, "Hz");

        AddStatus("Monitoring State", "Running");
        AddStatus("Data Source", "Simulation");
        AddStatus("Peak Power", "0.0 kW");
        AddStatus("Warning", "None");
    }

    /// <summary>
    /// 设置页面标题与副标题。
    /// </summary>
    /// <param name="title">标题。</param>
    /// <param name="subtitle">副标题。</param>
    private void SetHeader(string title, string subtitle)
    {
        Title = title;
        Subtitle = subtitle;
    }

    /// <summary>
    /// 添加一条指标。
    /// </summary>
    /// <param name="label">指标名称。</param>
    /// <param name="value">指标数值文字。</param>
    private void AddMetric(string label, string value)
    {
        Metrics.Add(new FunctionMetric(label, value));
    }

    /// <summary>
    /// 添加一条可调参数。
    /// </summary>
    /// <param name="label">参数名称。</param>
    /// <param name="value">初始值。</param>
    /// <param name="maximum">最大值。</param>
    /// <param name="unit">单位文字。</param>
    private void AddParameter(string label, double value, double maximum, string unit)
    {
        Parameters.Add(new FunctionParameter(label, value, maximum, unit));
    }

    /// <summary>
    /// 添加一条状态信息。
    /// </summary>
    /// <param name="label">状态名称。</param>
    /// <param name="value">状态值文字。</param>
    private void AddStatus(string label, string value)
    {
        StatusItems.Add(new FunctionMetric(label, value));
    }

    /// <summary>应用当前参数并提示结果（模拟操作）。</summary>
    private void Apply()
    {
        var values = Parameters.Select(parameter => $"{parameter.Label} {parameter.Value:F1}{parameter.Unit}");
        StatusMessage = $"Applied {Title} parameters: {string.Join("，", values)}";
    }

    /// <summary>恢复当前功能页的默认参数。</summary>
    private void Reset()
    {
        ApplyPreset(_functionKey);
        StatusMessage = $"{Title} parameters reset.";
    }

    /// <summary>返回设备总览页。</summary>
    private void GoHome()
    {
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.MachineDashboard);
    }
}
