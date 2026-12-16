using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 通用功能页（系统设置与功率监测）视图：仅承载界面与数据绑定，业务逻辑由对应的 ViewModel 负责。
/// </summary>
public partial class FunctionPageView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public FunctionPageView()
    {
        InitializeComponent();
    }
}