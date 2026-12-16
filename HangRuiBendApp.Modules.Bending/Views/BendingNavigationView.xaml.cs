using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 顶部导航栏视图：仅承载界面与数据绑定，业务逻辑由对应的 ViewModel 负责。
/// </summary>
public partial class BendingNavigationView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public BendingNavigationView()
    {
        InitializeComponent();
    }
}