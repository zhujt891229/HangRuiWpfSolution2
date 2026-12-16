using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 认证服务实现：内置演示账户，并按角色映射权限。
/// </summary>
public sealed class AuthService : IAuthService
{
    /// <summary>内置账户列表（演示用，密码均为 123456）。</summary>
    private readonly List<UserAccount> _accounts = new()
    {
        new UserAccount("operator", "操作员", "123456", UserRole.Operator),
        new UserAccount("engineer", "工程师", "123456", UserRole.Engineer),
        new UserAccount("admin", "管理员", "123456", UserRole.Administrator)
    };

    /// <summary>当前登录用户；未登录时为 null。</summary>
    public UserAccount? CurrentUser { get; private set; }

    /// <summary>登录状态变化时触发的事件。</summary>
    public event EventHandler? AuthChanged;

    /// <summary>
    /// 尝试登录：校验账户名与密码，忽略账户名大小写。
    /// </summary>
    /// <param name="userName">登录名。</param>
    /// <param name="password">登录密码。</param>
    /// <returns>登录成功返回 true，否则返回 false。</returns>
    public bool Login(string userName, string password)
    {
        var account = _accounts.FirstOrDefault(item =>
            string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));

        if (account is null || !string.Equals(account.Password, password, StringComparison.Ordinal))
        {
            return false;
        }

        CurrentUser = account;
        AuthChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>退出登录并清空当前用户。</summary>
    public void Logout()
    {
        if (CurrentUser is null)
        {
            return;
        }

        CurrentUser = null;
        AuthChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 判断当前用户是否具备指定权限。
    /// </summary>
    /// <param name="permission">待判断的权限。</param>
    /// <returns>已登录且具备权限返回 true，否则返回 false。</returns>
    public bool HasPermission(Permission permission)
    {
        return CurrentUser is not null && CurrentUser.Permissions.HasFlag(permission);
    }
}
