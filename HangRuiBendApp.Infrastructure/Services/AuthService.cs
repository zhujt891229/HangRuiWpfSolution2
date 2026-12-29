using System.Text.Json;
using System.Text.Json.Serialization;
using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 认证服务实现：管理登录状态、按角色判断功能权限，并把用户账户持久化到 SQLite 数据库。
/// </summary>
public sealed class AuthService : IAuthService
{
    /// <summary>密码哈希工具。</summary>
    private readonly PasswordHasher _passwordHasher = new();

    /// <summary>用户文件 JSON 序列化配置。</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>本地数据库服务。</summary>
    private readonly ILocalDatabase _database;

    /// <summary>旧版 users.json 路径，仅用于首次迁移。</summary>
    private readonly string _legacyUsersPath;

    /// <summary>用户账户列表。</summary>
    private readonly List<UserAccount> _accounts = new();

    /// <summary>
    /// 创建认证服务；数据库为空时自动从旧 users.json 迁移或使用内置演示账户。
    /// </summary>
    /// <param name="database">本地数据库服务。</param>
    /// <param name="legacyUsersPath">旧用户文件路径；为空时使用程序目录下 users.json。</param>
    public AuthService(ILocalDatabase database, string? legacyUsersPath = null)
    {
        _database = database;
        _legacyUsersPath = string.IsNullOrWhiteSpace(legacyUsersPath)
            ? Path.Combine(AppContext.BaseDirectory, "users.json")
            : legacyUsersPath;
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

        if (account is null || !account.IsEnabled || !VerifyPassword(account, password))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(account.Password))
        {
            MigratePlaintextPassword(account);
            SaveUsers();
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
        return PermissionPolicy.CanAccessView(CurrentUser?.Role, viewName);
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

        var stored = account.Clone();
        MigratePlaintextPassword(stored);
        _accounts.Add(stored);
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
        var userName = account.UserName.Trim();
        var displayName = account.DisplayName.Trim();
        if (existing is null
            || string.IsNullOrWhiteSpace(userName)
            || string.IsNullOrWhiteSpace(displayName))
        {
            return false;
        }

        var duplicate = _accounts.Any(item =>
            !ReferenceEquals(item, existing)
            && string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            return false;
        }

        var isCurrentUser = ReferenceEquals(existing, CurrentUser);
        if (isCurrentUser && !account.IsEnabled)
        {
            return false;
        }

        if (existing.Role == UserRole.Administrator
            && (account.Role != UserRole.Administrator || !account.IsEnabled)
            && CountEnabledAdministrators() <= 1)
        {
            return false;
        }

        existing.UserName = userName;
        existing.DisplayName = displayName;
        existing.Role = account.Role;
        existing.IsEnabled = account.IsEnabled;

        if (!string.IsNullOrWhiteSpace(account.Password))
        {
            var (hash, salt) = _passwordHasher.Hash(account.Password);
            existing.PasswordHash = hash;
            existing.PasswordSalt = salt;
            existing.Password = string.Empty;
        }
        else if (!string.IsNullOrWhiteSpace(existing.Password))
        {
            MigratePlaintextPassword(existing);
        }

        if (isCurrentUser)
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

    /// <summary>启用或停用指定用户账户。</summary>
    /// <param name="userName">登录名。</param>
    /// <param name="isEnabled">是否启用。</param>
    /// <returns>状态变更成功返回 true；不允许停用当前用户或最后一个管理员时返回 false。</returns>
    public bool SetUserEnabled(string userName, bool isEnabled)
    {
        var existing = _accounts.FirstOrDefault(item =>
            string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            return false;
        }

        if (!isEnabled && ReferenceEquals(existing, CurrentUser))
        {
            return false;
        }

        if (!isEnabled
            && existing.Role == UserRole.Administrator
            && CountEnabledAdministrators() <= 1)
        {
            return false;
        }

        existing.IsEnabled = isEnabled;
        SaveUsers();
        UsersChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>统计当前启用的管理员数量。</summary>
    /// <returns>启用的管理员数量。</returns>
    private int CountEnabledAdministrators()
    {
        return _accounts.Count(item => item.Role == UserRole.Administrator && item.IsEnabled);
    }

    /// <summary>验证密码：优先使用哈希，旧明文仅作兼容。</summary>
    private bool VerifyPassword(UserAccount account, string password)
    {
        if (!string.IsNullOrWhiteSpace(account.PasswordHash))
        {
            return _passwordHasher.Verify(password, account.PasswordHash, account.PasswordSalt);
        }

        return string.Equals(account.Password, password, StringComparison.Ordinal);
    }

    /// <summary>把账户的明文密码迁移为哈希，并清空明文。</summary>
    private void MigratePlaintextPassword(UserAccount account)
    {
        if (string.IsNullOrWhiteSpace(account.Password))
        {
            return;
        }

        var (hash, salt) = _passwordHasher.Hash(account.Password);
        account.PasswordHash = hash;
        account.PasswordSalt = salt;
        account.Password = string.Empty;
    }

    /// <summary>从数据库加载用户；数据库为空时迁移旧 users.json 或使用内置账户。</summary>
    private void LoadUsers()
    {
        var databaseUsers = _database.GetUsers();
        if (databaseUsers.Count > 0)
        {
            _accounts.AddRange(databaseUsers.Select(ToAccount));
            var migrated = false;
            foreach (var account in _accounts.Where(item => !string.IsNullOrWhiteSpace(item.Password)))
            {
                MigratePlaintextPassword(account);
                migrated = true;
            }

            if (migrated)
            {
                SaveUsers();
            }

            return;
        }

        if (File.Exists(_legacyUsersPath))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<UserAccount>>(File.ReadAllText(_legacyUsersPath), JsonOptions);
                if (loaded is not null && loaded.Count > 0)
                {
                    foreach (var account in loaded)
                    {
                        MigratePlaintextPassword(account);
                    }

                    _accounts.AddRange(loaded);
                    SaveUsers();
                    return;
                }
            }
            catch (JsonException)
            {
                // 旧文件损坏时回退到默认账户。
            }
        }

        var defaults = new[]
        {
            new UserAccount("operator", "Operator", "123456", UserRole.Operator),
            new UserAccount("engineer", "Engineer", "123456", UserRole.Engineer),
            new UserAccount("admin", "Administrator", "123456", UserRole.Administrator)
        };
        foreach (var account in defaults)
        {
            MigratePlaintextPassword(account);
        }

        _accounts.AddRange(defaults);
        SaveUsers();
    }

    /// <summary>把数据库实体转换为账户模型。</summary>
    /// <param name="entity">用户实体。</param>
    /// <returns>账户模型。</returns>
    private static UserAccount ToAccount(UserEntity entity)
    {
        return new UserAccount
        {
            UserName = entity.UserName,
            DisplayName = entity.DisplayName,
            Password = entity.Password,
            PasswordHash = entity.PasswordHash,
            PasswordSalt = entity.PasswordSalt,
            Role = Enum.TryParse(entity.Role, out UserRole role) ? role : UserRole.Operator,
            IsEnabled = entity.IsEnabled
        };
    }

    /// <summary>把账户模型转换为数据库实体。</summary>
    /// <param name="account">账户模型。</param>
    /// <returns>用户实体。</returns>
    private static UserEntity ToEntity(UserAccount account)
    {
        return new UserEntity
        {
            UserName = account.UserName,
            DisplayName = account.DisplayName,
            Password = string.IsNullOrWhiteSpace(account.PasswordHash) ? account.Password : string.Empty,
            PasswordHash = account.PasswordHash,
            PasswordSalt = account.PasswordSalt,
            Role = account.Role.ToString(),
            IsEnabled = account.IsEnabled,
            UpdatedAt = DateTime.Now
        };
    }

    /// <summary>把用户列表写入数据库。</summary>
    private void SaveUsers()
    {
        try
        {
            _database.SaveUsers(_accounts.Select(ToEntity));
        }
        catch (Exception)
        {
            // 写入失败不影响程序继续运行。
        }
    }
}
