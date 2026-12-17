using System.Text.Json;
using System.Text.Json.Serialization;
using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 认证服务实现：管理登录状态、按角色判断功能权限，并把用户账户持久化到 JSON 文件。
/// </summary>
public sealed class AuthService : IAuthService
{
    /// <summary>用户文件 JSON 序列化配置。</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>用户账户持久化文件路径。</summary>
    private readonly string _usersPath;

    /// <summary>用户账户列表。</summary>
    private readonly List<UserAccount> _accounts = new();

    /// <summary>
    /// 创建认证服务；若用户文件不存在则写入内置演示账户（密码均为 123456）。
    /// </summary>
    /// <param name="usersPath">用户文件路径；为空时使用程序目录下 users.json。</param>
    public AuthService(string? usersPath = null)
    {
        _usersPath = string.IsNullOrWhiteSpace(usersPath)
            ? Path.Combine(AppContext.BaseDirectory, "users.json")
            : usersPath;
        LoadUsers();
    }

    /// <summary>当前登录用户；未登录时为 null。</summary>
    public UserAccount? CurrentUser { get; private set; }

    /// <summary>全部用户账户（只读快照）。</summary>
    public IReadOnlyList<UserAccount> Users => _accounts.Select(item => item.Clone()).ToList();

    /// <summary>登录状态变化时触发的事件。</summary>
    public event EventHandler? AuthChanged;

    /// <summary>用户列表变化时触发的事件。</summary>
    public event EventHandler? UsersChanged;

    /// <summary>
    /// 尝试登录：校验账户名与密码，忽略账户名大小写；禁用账户不能登录。
    /// </summary>
    /// <param name="userName">登录名。</param>
    /// <param name="password">登录密码。</param>
    /// <returns>登录成功返回 true，否则返回 false。</returns>
    public bool Login(string userName, string password)
    {
        var account = _accounts.FirstOrDefault(item =>
            string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));

        if (account is null || !account.IsEnabled || !string.Equals(account.Password, password, StringComparison.Ordinal))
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

    /// <summary>判断当前用户是否有权限访问指定视图。</summary>
    /// <param name="viewName">视图名称。</param>
    /// <returns>允许访问返回 true。</returns>
    public bool CanAccessView(string viewName)
    {
        if (CurrentUser is null)
        {
            return false;
        }

        if (viewName.Contains("Recipe", StringComparison.OrdinalIgnoreCase))
        {
            return HasPermission(Permission.EditRecipe) || HasPermission(Permission.ViewMachine);
        }

        if (viewName.Contains("Io", StringComparison.OrdinalIgnoreCase)
            || viewName.Contains("Axis", StringComparison.OrdinalIgnoreCase)
            || viewName.Contains("Subsystem", StringComparison.OrdinalIgnoreCase)
            || viewName.Contains("Communication", StringComparison.OrdinalIgnoreCase))
        {
            return HasPermission(Permission.ViewMonitor) || HasPermission(Permission.SystemSettings);
        }

        if (viewName.Contains("History", StringComparison.OrdinalIgnoreCase)
            || viewName.Contains("Trend", StringComparison.OrdinalIgnoreCase)
            || viewName.Contains("Report", StringComparison.OrdinalIgnoreCase))
        {
            return HasPermission(Permission.ViewHistory) || HasPermission(Permission.ViewReport);
        }

        if (viewName.Contains("User", StringComparison.OrdinalIgnoreCase))
        {
            return HasPermission(Permission.ManageUsers) || HasPermission(Permission.SystemSettings);
        }

        if (viewName.Contains("Settings", StringComparison.OrdinalIgnoreCase))
        {
            return HasPermission(Permission.SystemSettings) || HasPermission(Permission.ManageUsers);
        }

        return HasPermission(Permission.ViewMachine) || HasPermission(Permission.ManualControl);
    }

    /// <summary>判断当前用户是否有权限写入指定点位。</summary>
    /// <param name="rule">点位写权限规则。</param>
    /// <returns>允许写入返回 true。</returns>
    public bool CanWriteTag(TagPermissionRule rule)
    {
        return HasPermission(rule.RequiredPermission);
    }

    /// <summary>新增用户账户。</summary>
    /// <param name="account">待新增账户。</param>
    /// <returns>新增成功返回 true。</returns>
    public bool AddUser(UserAccount account)
    {
        if (string.IsNullOrWhiteSpace(account.UserName)
            || string.IsNullOrWhiteSpace(account.DisplayName)
            || string.IsNullOrWhiteSpace(account.Password)
            || _accounts.Any(item => string.Equals(item.UserName, account.UserName, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        _accounts.Add(account.Clone());
        SaveUsers();
        UsersChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>更新已有用户账户。</summary>
    /// <param name="originalUserName">原登录名。</param>
    /// <param name="account">更新后的账户信息。</param>
    /// <returns>更新成功返回 true。</returns>
    public bool UpdateUser(string originalUserName, UserAccount account)
    {
        var existing = _accounts.FirstOrDefault(item =>
            string.Equals(item.UserName, originalUserName, StringComparison.OrdinalIgnoreCase));
        if (existing is null
            || string.IsNullOrWhiteSpace(account.UserName)
            || string.IsNullOrWhiteSpace(account.DisplayName)
            || string.IsNullOrWhiteSpace(account.Password))
        {
            return false;
        }

        var duplicate = _accounts.Any(item =>
            !ReferenceEquals(item, existing)
            && string.Equals(item.UserName, account.UserName, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            return false;
        }

        var isCurrentUser = ReferenceEquals(existing, CurrentUser);
        existing.UserName = account.UserName.Trim();
        existing.DisplayName = account.DisplayName.Trim();
        existing.Password = account.Password;
        existing.Role = account.Role;
        existing.IsEnabled = account.IsEnabled;

        if (isCurrentUser && !existing.IsEnabled)
        {
            CurrentUser = null;
            AuthChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (isCurrentUser)
        {
            AuthChanged?.Invoke(this, EventArgs.Empty);
        }

        SaveUsers();
        UsersChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>删除指定用户账户。</summary>
    /// <param name="userName">登录名。</param>
    /// <returns>删除成功返回 true；当前登录用户或最后一个管理员不可删除。</returns>
    public bool DeleteUser(string userName)
    {
        var existing = _accounts.FirstOrDefault(item =>
            string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));
        if (existing is null
            || ReferenceEquals(existing, CurrentUser)
            || (existing.Role == UserRole.Administrator && _accounts.Count(item => item.Role == UserRole.Administrator) <= 1))
        {
            return false;
        }

        _accounts.Remove(existing);
        SaveUsers();
        UsersChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>从文件加载用户；文件不存在或损坏时恢复内置演示账户。</summary>
    private void LoadUsers()
    {
        if (File.Exists(_usersPath))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<UserAccount>>(File.ReadAllText(_usersPath), JsonOptions);
                if (loaded is not null && loaded.Count > 0)
                {
                    _accounts.Clear();
                    _accounts.AddRange(loaded);
                    return;
                }
            }
            catch (JsonException)
            {
                // 文件损坏时回退到默认账户。
            }
        }

        _accounts.Clear();
        _accounts.AddRange(new[]
        {
            new UserAccount("operator", "操作员", "123456", UserRole.Operator),
            new UserAccount("engineer", "工程师", "123456", UserRole.Engineer),
            new UserAccount("admin", "管理员", "123456", UserRole.Administrator)
        });
        SaveUsers();
    }

    /// <summary>把用户列表写回 JSON 文件。</summary>
    private void SaveUsers()
    {
        try
        {
            var directory = Path.GetDirectoryName(_usersPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(_usersPath, JsonSerializer.Serialize(_accounts, JsonOptions));
        }
        catch (Exception)
        {
            // 写入失败不影响程序继续运行。
        }
    }
}
