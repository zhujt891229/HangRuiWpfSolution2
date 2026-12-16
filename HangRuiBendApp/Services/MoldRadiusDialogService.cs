using System.Windows;
using HangRuiBendApp.Views;

namespace HangRuiBendApp.Services;

/// <summary>
/// 弯模半径对话框服务：向界面层提供统一的弯模半径输入入口。
/// </summary>
public interface IMoldRadiusDialogService
{
    /// <summary>
    /// 显示弯模半径输入对话框。
    /// </summary>
    /// <returns>用户确认的弯模半径（mm）；取消时返回 null。</returns>
    double? ShowMoldRadiusDialog();
}

/// <summary>
/// 弯模半径对话框服务实现：创建并显示弯模半径窗口。
/// </summary>
public sealed class MoldRadiusDialogService : IMoldRadiusDialogService
{
    /// <summary>
    /// 显示弯模半径输入对话框。
    /// </summary>
    /// <returns>用户确认的弯模半径（mm）；取消时返回 null。</returns>
    public double? ShowMoldRadiusDialog()
    {
        var window = new MoldRadiusDialog
        {
            Owner = Application.Current.MainWindow
        };
        return window.ShowDialog() == true ? window.MoldRadius : null;
    }
}
