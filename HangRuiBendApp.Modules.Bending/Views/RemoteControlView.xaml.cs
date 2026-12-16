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
}