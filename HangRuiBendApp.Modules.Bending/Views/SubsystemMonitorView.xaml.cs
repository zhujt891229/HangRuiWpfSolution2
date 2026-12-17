using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 分系统监控视图：按上料、弯曲、测量、平台四个系统展示对应点位与实时值。
/// </summary>
public partial class SubsystemMonitorView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public SubsystemMonitorView()
    {
        InitializeComponent();
    }
}
