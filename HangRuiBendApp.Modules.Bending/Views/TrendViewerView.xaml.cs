using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 历史趋势视图：使用 WPF 原生 Polyline 绘制点位历史曲线。
/// </summary>
public partial class TrendViewerView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public TrendViewerView()
    {
        InitializeComponent();
    }
}
