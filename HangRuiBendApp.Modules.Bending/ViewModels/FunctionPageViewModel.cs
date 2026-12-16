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
    private string _title = "系统设置";

    /// <summary>页面副标题。</summary>
    private string _subtitle = string.Empty;

    /// <summary>状态提示文字。</summary>
    private string _statusMessage = "参数未应用。";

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

        StatusMessage = $"已打开{Title}，当前显示模拟数据。";
    }

    /// <summary>构建手动控制页的模拟内容。</summary>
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

    /// <summary>构建报警列表页的模拟内容。</summary>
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

    /// <summary>构建系统设置页的模拟内容。</summary>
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

    /// <summary>构建功率监测页的模拟内容。</summary>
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
        StatusMessage = $"已应用{Title}参数：{string.Join("，", values)}（模拟）。";
    }

    /// <summary>恢复当前功能页的默认参数。</summary>
    private void Reset()
    {
        ApplyPreset(_functionKey);
        StatusMessage = $"{Title}参数已复位。";
    }

    /// <summary>返回设备总览页。</summary>
    private void GoHome()
    {
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.MachineDashboard);
    }
}
