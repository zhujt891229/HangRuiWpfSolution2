using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public interface IAuthService
{
    UserAccount? CurrentUser { get; }

    bool IsLoggedIn => CurrentUser is not null;

    event EventHandler? AuthChanged;

    bool Login(string userName, string password);

    void Logout();

    bool HasPermission(Permission permission);
}
