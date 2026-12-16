using System.Windows;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 角度矫正对话框：输入两次实测尺寸 D1、D2 与基准距离，计算并确认角度矫正量。
/// </summary>
public partial class AngleCorrectionWindow : Window
{
    /// <summary>创建对话框并初始化界面。</summary>
    public AngleCorrectionWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// “确定”按钮事件：以确认结果关闭对话框。
    /// </summary>
    /// <param name="sender">事件发送方（按钮）。</param>
    /// <param name="e">路由事件参数。</param>
    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    /// <summary>
    /// “取消”按钮事件：以取消结果关闭对话框。
    /// </summary>
    /// <param name="sender">事件发送方（按钮）。</param>
    /// <param name="e">路由事件参数。</param>
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
