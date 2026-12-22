using System.Windows;
using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 侧边远程操作栏视图：仅承载界面与数据绑定，业务逻辑由对应的 ViewModel 负责。
/// </summary>
public partial class RemoteControlView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public RemoteControlView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 打开蓝牙设备弹窗。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void RemoteButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new BluetoothDeviceWindow
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
    }
}
