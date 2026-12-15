using System.Windows;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Views;

namespace HangRuiBendApp.Services;

public interface ILoginDialogService
{
    bool ShowLogin();
}

public sealed class LoginDialogService : ILoginDialogService
{
    private readonly IAuthService _authService;

    public LoginDialogService(IAuthService authService)
    {
        _authService = authService;
    }

    public bool ShowLogin()
    {
        var window = new LoginWindow(_authService)
        {
            Owner = Application.Current.MainWindow
        };
        return window.ShowDialog() == true;
    }
}
