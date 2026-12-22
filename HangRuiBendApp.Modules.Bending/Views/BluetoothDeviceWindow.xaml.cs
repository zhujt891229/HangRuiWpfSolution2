using System.Windows;
using HangRuiBendApp.Localization;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 蓝牙设备弹窗：当前提供扫描、连接、配对和设备列表占位，真实蓝牙逻辑待设备型号确认后接入。
/// </summary>
public partial class BluetoothDeviceWindow : Window
{
    /// <summary>创建蓝牙设备弹窗。</summary>
    public BluetoothDeviceWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 扫描设备占位操作。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void Scan_Click(object sender, RoutedEventArgs e)
    {
        ShowPendingMessage("扫描设备：蓝牙设备型号待确认，功能暂未实现。");
    }

    /// <summary>
    /// 建立连接占位操作。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        ShowPendingMessage("建立连接：蓝牙设备型号待确认，功能暂未实现。");
    }

    /// <summary>
    /// 配对处理占位操作。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void Pair_Click(object sender, RoutedEventArgs e)
    {
        ShowPendingMessage("配对处理：蓝牙设备型号待确认，功能暂未实现。");
    }

    /// <summary>
    /// 关闭弹窗。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    /// <summary>
    /// 显示功能待接入提示。
    /// </summary>
    /// <param name="message">中文提示。</param>
    private static void ShowPendingMessage(string message)
    {
        var window = Application.Current.Windows.OfType<BluetoothDeviceWindow>().FirstOrDefault();
        if (window is not null)
        {
            window.StatusTextBlock.Text = LocalizationManager.Translate(message);
        }
    }
}
