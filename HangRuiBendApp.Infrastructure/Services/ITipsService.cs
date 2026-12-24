namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 轻量提示服务：类似 SunnyUI ShowTips，操作成功后弹出自动消失的非阻塞提示。
/// </summary>
public interface ITipsService
{
    /// <summary>显示成功提示（绿色对勾）。</summary>
    /// <param name="message">提示文本。</param>
    void ShowSuccess(string message);

    /// <summary>显示信息提示（蓝色）。</summary>
    /// <param name="message">提示文本。</param>
    void ShowInfo(string message);

    /// <summary>显示警告提示（橙色）。</summary>
    /// <param name="message">提示文本。</param>
    void ShowWarning(string message);

    /// <summary>显示错误提示（红色）。</summary>
    /// <param name="message">提示文本。</param>
    void ShowError(string message);
}
