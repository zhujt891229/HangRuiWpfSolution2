using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 报警统计视图：按时间范围展示报警频次、MTTR、MTBF 与代码/区域分布。
/// </summary>
public partial class AlarmStatisticsView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public AlarmStatisticsView()
    {
        InitializeComponent();
    }
}
