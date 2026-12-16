namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 用户角色枚举：决定登录后可以执行的操作范围。
/// </summary>
public enum UserRole
{
    /// <summary>操作员：可手动操作与确认报警。</summary>
    Operator,

    /// <summary>工程师：可手动操作、编辑并下发配方、确认报警。</summary>
    Engineer,

    /// <summary>管理员：拥有全部权限。</summary>
    Administrator
}
