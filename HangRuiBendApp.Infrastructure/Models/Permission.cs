namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 功能权限枚举：使用位标志组合，支持功能级、画面级和危险操作级授权。
/// 注意：1~16 为旧版本权限值，保留不变以兼容现有配置与调用。
/// </summary>
[Flags]
public enum Permission
{
    /// <summary>无任何权限。</summary>
    None = 0,

    /// <summary>手动操作权限（旧）。</summary>
    ManualControl = 1,

    /// <summary>编辑配方权限（旧）。</summary>
    EditRecipe = 2,

    /// <summary>下发配方权限（旧）。</summary>
    DownloadRecipe = 4,

    /// <summary>确认报警权限（旧）。</summary>
    AlarmAcknowledge = 8,

    /// <summary>系统设置权限（旧）。</summary>
    SystemSettings = 16,

    /// <summary>查看设备运行状态与点位。</summary>
    ViewMachine = 32,

    /// <summary>查看 IO 与轴状态等监控画面。</summary>
    ViewMonitor = 64,

    /// <summary>查看历史趋势与历史数据。</summary>
    ViewHistory = 128,

    /// <summary>查看报表与导出数据。</summary>
    ViewReport = 256,

    /// <summary>写入普通工艺参数。</summary>
    WriteParameter = 512,

    /// <summary>写入关键工艺参数，如折弯角度、半径。</summary>
    WriteCriticalParameter = 1024,

    /// <summary>执行点动或普通动作。</summary>
    WriteMotion = 2048,

    /// <summary>执行危险动作，如启动自动循环、模具动作、回零。</summary>
    WriteDangerousAction = 4096,

    /// <summary>管理用户账号与角色权限。</summary>
    ManageUsers = 8192,

    /// <summary>全部权限。</summary>
    All = ManualControl | EditRecipe | DownloadRecipe | AlarmAcknowledge | SystemSettings
          | ViewMachine | ViewMonitor | ViewHistory | ViewReport
          | WriteParameter | WriteCriticalParameter | WriteMotion | WriteDangerousAction | ManageUsers
}
