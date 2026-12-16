using System.Windows;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Views;

namespace HangRuiBendApp.Services;

/// <summary>
/// 登录对话框服务：向界面层提供统一的登录入口。
/// </summary>
public interface ILoginDialogService
{
    /// <summary>
    /// 显示登录对话框。
    /// </summary>
    /// <returns>登录成功返回 true，否则返回 false。</returns>
    bool ShowLogin();
}

/// <summary>
/// 登录对话框服务实现：创建并显示登录窗口。
/// </summary>
public sealed class LoginDialogService : ILoginDialogService
{
    /// <summary>认证服务，登录窗口使用它完成账号校验。</summary>
    private readonly IAuthService _authService;

    /// <summary>
    /// 创建登录对话框服务。
    /// </summary>
    /// <param name="authService">认证服务。</param>
    public LoginDialogService(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// 显示登录对话框。
    /// </summary>
    /// <returns>登录成功返回 true，否则返回 false。</returns>
    public bool ShowLogin()
    {
        var window = new LoginWindow(_authService)
        {
            Owner = Application.Current.MainWindow
        };
        return window.ShowDialog() == true;
    }
}
