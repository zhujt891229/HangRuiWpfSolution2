namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 用户账户：包含登录名、显示名、密码与角色，并按角色推导可用权限集合。
/// </summary>
public sealed class UserAccount
{
    /// <summary>
    /// 创建用户账户。
    /// </summary>
    /// <param name="userName">登录名。</param>
    /// <param name="displayName">显示名称。</param>
    /// <param name="password">登录密码。</param>
    /// <param name="role">用户角色。</param>
    public UserAccount(string userName, string displayName, string password, UserRole role)
    {
        UserName = userName;
        DisplayName = displayName;
        Password = password;
        Role = role;
    }

    /// <summary>登录名。</summary>
    public string UserName { get; }

    /// <summary>显示名称，用于日志记录。</summary>
    public string DisplayName { get; }

    /// <summary>登录密码。</summary>
    public string Password { get; }

    /// <summary>用户角色。</summary>
    public UserRole Role { get; }

    /// <summary>按角色推导出的权限集合。</summary>
    public Permission Permissions => Role switch
    {
        UserRole.Administrator => Permission.All,
        UserRole.Engineer => Permission.ManualControl | Permission.EditRecipe |
                             Permission.DownloadRecipe | Permission.AlarmAcknowledge,
        _ => Permission.ManualControl | Permission.AlarmAcknowledge
    };
}
