using System.Text.Json.Serialization;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 用户账户：包含登录名、显示名、密码、角色与启用状态，并按角色推导可用权限集合。
/// </summary>
public sealed class UserAccount
{
    /// <summary>创建空白用户账户，用于 JSON 反序列化。</summary>
    public UserAccount()
    {
    }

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
    public string UserName { get; set; } = string.Empty;

    /// <summary>显示名称，用于日志记录。</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>登录密码输入；保存哈希后为空，仅用于输入和旧数据兼容。</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>PBKDF2 密码哈希。</summary>
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>PBKDF2 盐。</summary>
    [JsonIgnore]
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>用户角色。</summary>
    public UserRole Role { get; set; } = UserRole.Operator;

    /// <summary>账户是否启用；禁用后不能登录。</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>账户状态显示文字；界面可交给本地化管理器翻译。</summary>
    [JsonIgnore]
    public string StatusText => IsEnabled ? "Enable" : "Disable";

    /// <summary>角色中文显示文字，用于查询匹配与界面展示。</summary>
    [JsonIgnore]
    public string RoleText => Role switch
    {
        UserRole.Administrator => "Administrator",
        UserRole.Engineer => "Engineer",
        _ => "Operator"
    };

    /// <summary>按角色推导出的权限集合（不写入 JSON）。</summary>
    [JsonIgnore]
    public Permission Permissions => Role switch
    {
        UserRole.Administrator => Permission.All,
        UserRole.Engineer => Permission.ManualControl | Permission.EditRecipe
                             | Permission.DownloadRecipe | Permission.AlarmAcknowledge
                             | Permission.ViewMachine | Permission.ViewMonitor | Permission.ViewHistory
                             | Permission.WriteParameter | Permission.WriteCriticalParameter
                             | Permission.WriteMotion,
        _ => Permission.ManualControl | Permission.AlarmAcknowledge
             | Permission.ViewMachine | Permission.ViewMonitor
    };

    /// <summary>创建当前账户的副本，避免界面直接修改已持久化对象。</summary>
    /// <returns>账户副本。</returns>
    public UserAccount Clone()
    {
        return new UserAccount
        {
            UserName = UserName,
            DisplayName = DisplayName,
            Password = Password,
            PasswordHash = PasswordHash,
            PasswordSalt = PasswordSalt,
            Role = Role,
            IsEnabled = IsEnabled
        };
    }
}
