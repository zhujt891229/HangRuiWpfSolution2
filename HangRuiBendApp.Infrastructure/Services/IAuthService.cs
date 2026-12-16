using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 认证服务：管理登录状态并按角色判断功能权限。
/// </summary>
public interface IAuthService
{
    /// <summary>当前登录用户；未登录时为 null。</summary>
    UserAccount? CurrentUser { get; }

    /// <summary>当前是否已登录。</summary>
    bool IsLoggedIn => CurrentUser is not null;

    /// <summary>登录状态变化时触发的事件。</summary>
    event EventHandler? AuthChanged;

    /// <summary>
    /// 尝试登录。
    /// </summary>
    /// <param name="userName">登录名。</param>
    /// <param name="password">登录密码。</param>
    /// <returns>登录成功返回 true，否则返回 false。</returns>
    bool Login(string userName, string password);

    /// <summary>退出登录。</summary>
    void Logout();

    /// <summary>
    /// 判断当前用户是否具备指定权限。
    /// </summary>
    /// <param name="permission">待判断的权限。</param>
    /// <returns>具备权限返回 true，否则返回 false。</returns>
    bool HasPermission(Permission permission);
}
