using System.Globalization;
using System.Windows;

namespace HangRuiBendApp.Views;

/// <summary>
/// 弯模半径对话框：输入本次折弯使用的弯模半径。
/// </summary>
public partial class MoldRadiusDialog : Window
{
    /// <summary>创建对话框并自动聚焦半径输入框。</summary>
    public MoldRadiusDialog()
    {
        InitializeComponent();
        RadiusTextBox.Focus();
    }

    /// <summary>用户确认的弯模半径（mm）；未确认时为 0。</summary>
    public double MoldRadius { get; private set; }

    /// <summary>
    /// “确定”按钮事件：校验半径为正数后确认并关闭对话框。
    /// </summary>
    /// <param name="sender">事件发送方（按钮）。</param>
    /// <param name="e">路由事件参数。</param>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(RadiusTextBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var radius)
            || radius <= 0)
        {
            ErrorTextBlock.Text = "Please enter a number greater than 0.";
            return;
        }

        MoldRadius = radius;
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
