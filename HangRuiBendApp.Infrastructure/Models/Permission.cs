namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 功能权限枚举：使用位标志组合，便于按位判断用户是否具备某项权限。
/// </summary>
[Flags]
public enum Permission
{
    /// <summary>无任何权限。</summary>
    None = 0,

    /// <summary>手动操作权限。</summary>
    ManualControl = 1,

    /// <summary>编辑配方权限。</summary>
    EditRecipe = 2,

    /// <summary>下发配方权限。</summary>
    DownloadRecipe = 4,

    /// <summary>确认报警权限。</summary>
    AlarmAcknowledge = 8,

    /// <summary>系统设置权限。</summary>
    SystemSettings = 16,

    /// <summary>全部权限。</summary>
    All = ManualControl | EditRecipe | DownloadRecipe | AlarmAcknowledge | SystemSettings
}
