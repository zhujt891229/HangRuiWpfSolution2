using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly List<UserAccount> _accounts = new()
    {
        new UserAccount("operator", "操作员", "123456", UserRole.Operator),
        new UserAccount("engineer", "工程师", "123456", UserRole.Engineer),
        new UserAccount("admin", "管理员", "123456", UserRole.Administrator)
    };

    public UserAccount? CurrentUser { get; private set; }

    public event EventHandler? AuthChanged;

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

    public void Logout()
    {
        if (CurrentUser is null)
        {
            return;
        }

        CurrentUser = null;
        AuthChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool HasPermission(Permission permission)
    {
        return CurrentUser is not null && CurrentUser.Permissions.HasFlag(permission);
    }
}
