namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 登录对话框服务：向界面层提供统一的登录入口。
/// </summary>
public interface ILoginDialogService
{
    /// <summary>
    /// 显示登录对话框。
    /// </summary>
    /// <returns>登录成功返回 true，否则返回 false。</returns>
    bool ShowLogin();
}
