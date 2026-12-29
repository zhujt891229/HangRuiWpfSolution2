using System.Windows;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending.ViewModels;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 用户新增/编辑弹窗。
/// </summary>
public partial class UserEditWindow : Window
{
    /// <summary>创建用户编辑弹窗。</summary>
    public UserEditWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 密码框内容变化时写回 ViewModel。
    /// </summary>
    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UserEditViewModel viewModel)
        {
            viewModel.Password = PasswordBox.Password;
        }
    }

    /// <summary>
    /// 确定按钮：校验通过后关闭弹窗。
    /// </summary>
    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is UserEditViewModel viewModel && !viewModel.Validate())
        {
            MessageBox.Show(
                LocalizationManager.Translate(viewModel.StatusMessage),
                LocalizationManager.Translate("Validation Failed"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// 取消按钮：关闭弹窗。
    /// </summary>
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
