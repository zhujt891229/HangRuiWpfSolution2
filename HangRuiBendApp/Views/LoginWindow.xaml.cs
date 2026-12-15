using System.Windows;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Views;

public partial class LoginWindow : Window
{
    private readonly IAuthService _authService;

    public LoginWindow(IAuthService authService)
    {
        _authService = authService;
        InitializeComponent();
        UserNameTextBox.Focus();
    }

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

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
