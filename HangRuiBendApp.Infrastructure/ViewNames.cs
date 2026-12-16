namespace HangRuiBendApp.Infrastructure;

/// <summary>
/// 视图名称常量集合：各功能页面的导航键名，模块据此注册视图与执行导航。
/// </summary>
public static class ViewNames
{
    /// <summary>设备总览页。</summary>
    public const string MachineDashboard = "MachineDashboardView";

    /// <summary>工艺参数页。</summary>
    public const string ProcessParameters = "ProcessParametersView";

    /// <summary>配方管理页。</summary>
    public const string RecipeManagement = "RecipeManagementView";

    /// <summary>手动操作页。</summary>
    public const string ManualControl = "ManualControlView";

    /// <summary>报警列表页。</summary>
    public const string AlarmList = "AlarmListView";

    /// <summary>系统设置页。</summary>
    public const string SystemSettings = "SystemSettingsView";

    /// <summary>功率监控页。</summary>
    public const string PowerMonitor = "PowerMonitorView";

    /// <summary>通信诊断页。</summary>
    public const string CommunicationDiagnostics = "CommunicationDiagnosticsView";

    /// <summary>折弯 3D 演示页。</summary>
    public const string BendSimulation = "BendSimulationView";
}
