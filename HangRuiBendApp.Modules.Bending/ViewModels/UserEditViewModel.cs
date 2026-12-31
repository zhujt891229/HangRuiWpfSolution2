using HangRuiBendApp.Infrastructure.Models;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 用户新增/编辑弹窗 ViewModel。
/// </summary>
public sealed class UserEditViewModel : BindableBase
{
    private string _userName = string.Empty;
    private string _displayName = string.Empty;
    private string _password = string.Empty;
    private UserRole _role = UserRole.Operator;
    private bool _isEnabled = true;
    private string _statusMessage = string.Empty;
    private string _originalUserName = string.Empty;
    private readonly HashSet<string> _existingUserNames;

    /// <summary>
    /// 创建用户编辑 ViewModel。
    /// </summary>
    /// <param name="account">编辑的用户；新增时传 null。</param>
    /// <param name="isNew">是否为新增模式。</param>
    /// <param name="existingUserNames">现有登录名，用于查重。</param>
    public UserEditViewModel(UserAccount? account, bool isNew, IEnumerable<string>? existingUserNames = null)
    {
        IsNew = isNew;
        Roles = Enum.GetValues<UserRole>().ToList();
        _existingUserNames = new HashSet<string>(
            existingUserNames ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);

        if (account is null)
        {
            return;
        }

        _originalUserName = account.UserName;
        _userName = account.UserName;
        _displayName = account.DisplayName;
        _role = account.Role;
        _isEnabled = account.IsEnabled;
    }

    /// <summary>是否为新增模式。</summary>
    public bool IsNew { get; }

    /// <summary>弹窗标题。</summary>
    public string Title => IsNew ? "Add User" : "Edit User";

    /// <summary>可选角色列表。</summary>
    public IReadOnlyList<UserRole> Roles { get; }

    /// <summary>原登录名，用于更新时定位账户。</summary>
    public string OriginalUserName => _originalUserName;

    /// <summary>登录名。</summary>
    public string UserName
    {
        get => _userName;
        set => SetProperty(ref _userName, value);
    }

    /// <summary>显示名称。</summary>
    public string DisplayName
    {
        get => _displayName;
        set => SetProperty(ref _displayName, value);
    }

    /// <summary>密码；编辑时留空表示保持原密码。</summary>
    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    /// <summary>用户角色。</summary>
    public UserRole Role
    {
        get => _role;
        set => SetProperty(ref _role, value);
    }

    /// <summary>是否启用账户。</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set => SetProperty(ref _isEnabled, value);
    }

    /// <summary>校验失败提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>
    /// 校验输入。
    /// </summary>
    /// <returns>通过校验返回 true。</returns>
    public bool Validate()
    {
        var userName = UserName.Trim();
        if (string.IsNullOrWhiteSpace(userName) || userName.Any(char.IsWhiteSpace))
        {
            StatusMessage = "Login name cannot be empty or contain spaces.";
            return false;
        }

        if (_existingUserNames.Contains(userName)
            && (IsNew || !string.Equals(userName, OriginalUserName, StringComparison.OrdinalIgnoreCase)))
        {
            StatusMessage = "Login name already exists. Please choose another one.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(DisplayName))
        {
            StatusMessage = "Display name cannot be empty.";
            return false;
        }

        if (IsNew && string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "Password is required for a new user.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(Password) && Password.Length < 6)
        {
            StatusMessage = "Password must be at least 6 characters.";
            return false;
        }

        StatusMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// 根据弹窗输入生成用户账户。
    /// </summary>
    /// <returns>用户账户。</returns>
    public UserAccount ToAccount()
    {
        return new UserAccount
        {
            UserName = UserName.Trim(),
            DisplayName = DisplayName.Trim(),
            Password = Password,
            Role = Role,
            IsEnabled = IsEnabled
        };
    }
}
