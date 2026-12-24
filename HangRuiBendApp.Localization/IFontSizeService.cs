namespace HangRuiBendApp.Localization;

/// <summary>
/// 最小字体服务：控制界面允许的最小字号，提供 13 / 15 两档并持久化。
/// </summary>
public interface IFontSizeService
{
    /// <summary>当前最小字号（13 或 15）。</summary>
    int MinFontSize { get; }

    /// <summary>可选最小字号列表。</summary>
    IReadOnlyList<int> FontSizeOptions { get; }

    /// <summary>最小字号切换时触发。</summary>
    event EventHandler? FontSizeChanged;

    /// <summary>设置最小字号并持久化。</summary>
    /// <param name="size">目标最小字号。</param>
    void SetMinFontSize(int size);
}
