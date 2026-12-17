using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 轴状态监控视图：显示关键伺服轴位置、速度、使能与原点信号。
/// </summary>
public partial class AxisMonitorView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public AxisMonitorView()
    {
        InitializeComponent();
    }
}
