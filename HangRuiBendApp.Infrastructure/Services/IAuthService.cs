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

    /// <summary>判断当前用户是否有权限访问指定视图。</summary>
    /// <param name="viewName">视图名称。</param>
    /// <returns>允许访问返回 true。</returns>
    bool CanAccessView(string viewName);

    /// <summary>判断当前用户是否有权限写入指定点位。</summary>
    /// <param name="rule">点位写权限规则。</param>
    /// <returns>允许写入返回 true。</returns>
    bool CanWriteTag(TagPermissionRule rule);

    /// <summary>全部用户账户（只读快照）。</summary>
    IReadOnlyList<UserAccount> Users { get; }

    /// <summary>用户列表变化时触发的事件。</summary>
    event EventHandler? UsersChanged;

    /// <summary>新增用户账户。</summary>
    /// <param name="account">待新增账户。</param>
    /// <returns>新增成功返回 true；登录名重复或无效返回 false。</returns>
    bool AddUser(UserAccount account);

    /// <summary>更新已有用户账户。</summary>
    /// <param name="originalUserName">原登录名，用于定位账户。</param>
    /// <param name="account">更新后的账户信息。</param>
    /// <returns>更新成功返回 true。</returns>
    bool UpdateUser(string originalUserName, UserAccount account);

    /// <summary>删除指定用户账户。</summary>
    /// <param name="userName">登录名。</param>
    /// <returns>删除成功返回 true；不允许删除当前登录用户时返回 false。</returns>
    bool DeleteUser(string userName);

    /// <summary>启用或停用指定用户账户。</summary>
    /// <param name="userName">登录名。</param>
    /// <param name="isEnabled">是否启用。</param>
    /// <returns>状态变更成功返回 true；不允许停用当前用户或最后一个管理员时返回 false。</returns>
    bool SetUserEnabled(string userName, bool isEnabled);
}
