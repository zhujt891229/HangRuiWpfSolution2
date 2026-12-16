using System.Windows;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Views;

/// <summary>
/// 登录窗口：输入用户名与密码并调用认证服务完成登录校验。
/// </summary>
public partial class LoginWindow : Window
{
    /// <summary>认证服务，用于校验登录凭据。</summary>
    private readonly IAuthService _authService;

    /// <summary>
    /// 创建登录窗口并自动聚焦用户名输入框。
    /// </summary>
    /// <param name="authService">认证服务。</param>
    public LoginWindow(IAuthService authService)
    {
        _authService = authService;
        InitializeComponent();
        UserNameTextBox.Focus();
    }

    /// <summary>
    /// “登录”按钮事件：校验输入并调用认证服务登录。
    /// </summary>
    /// <param name="sender">事件发送方（按钮）。</param>
    /// <param name="e">路由事件参数。</param>
    private void Login_Click(object sender, RoutedEventArgs e)
    {
        var userName = UserNameTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            ErrorTextBlock.Text = "请输入用户名和密码。";
            return;
        }

        if (!_authService.Login(userName, password))
        {
            ErrorTextBlock.Text = "用户名或密码错误。";
            return;
        }

        DialogResult = true;
        Close();
    }

    /// <summary>
    /// “取消”按钮事件：以取消结果关闭对话框。
    /// </summary>
    /// <param name="sender">事件发送方（按钮）。</param>
    /// <param name="e">路由事件参数。</param>
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
