using System.Windows;
using HangRuiBendApp.Modules.Bending.ViewModels;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 配方新增/编辑弹窗。
/// </summary>
public partial class RecipeEditWindow : Window
{
    /// <summary>创建配方编辑弹窗。</summary>
    public RecipeEditWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 校验并保存配方。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is RecipeEditViewModel viewModel && !viewModel.Validate())
        {
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// 取消编辑。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
