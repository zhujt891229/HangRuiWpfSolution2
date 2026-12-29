using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
            ErrorTextBlock.Text = "Please enter username and password.";
            return;
        }

        if (!_authService.Login(userName, password))
        {
            ErrorTextBlock.Text = "Invalid username or password.";
            return;
        }

        DialogResult = true;
        Close();
    }

    /// <summary>
    /// 登录窗口键盘事件：在用户名或密码输入框按 Enter 时执行登录。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">键盘事件参数。</param>
    private void LoginWindow_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter
            || !(e.OriginalSource is TextBox || e.OriginalSource is PasswordBox))
        {
            return;
        }

        e.Handled = true;
        Login_Click(this, new RoutedEventArgs());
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
