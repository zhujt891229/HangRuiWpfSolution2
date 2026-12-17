using System.Windows.Controls;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 用户管理视图：展示账户列表与编辑表单，仅管理员可修改。
/// </summary>
public partial class UserManagementView : UserControl
{
    /// <summary>创建视图并初始化界面。</summary>
    public UserManagementView()
    {
        InitializeComponent();
    }
}
