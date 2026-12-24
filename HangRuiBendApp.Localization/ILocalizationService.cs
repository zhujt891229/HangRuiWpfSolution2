namespace HangRuiBendApp.Localization;

/// <summary>界面本地化服务：管理当前语言、翻译文本并持久化语言设置。</summary>
public interface ILocalizationService
{
    /// <summary>当前语言代码。</summary>
    string CurrentLanguage { get; }

    /// <summary>当前是否为英文界面。</summary>
    bool IsEnglish { get; }

    /// <summary>可选语言列表。</summary>
    IReadOnlyList<LanguageOption> Languages { get; }

    /// <summary>语言切换时触发。</summary>
    event EventHandler? LanguageChanged;

    /// <summary>切换界面语言。</summary>
    /// <param name="languageCode">语言代码。</param>
    void SetLanguage(string languageCode);

    /// <summary>把中文源文本翻译为当前语言文本。</summary>
    /// <param name="text">中文源文本。</param>
    /// <returns>翻译后的文本；无匹配时返回原文。</returns>
    string Translate(string text);

    /// <summary>翻译结构化消息：仅匹配模板并保留参数原值，不使用词汇表兜底。</summary>
    /// <param name="text">中文消息文本。</param>
    /// <returns>翻译后的消息；无匹配时返回原文。</returns>
    string TranslateMessage(string text);

    /// <summary>索引器：供绑定或按键查询使用。</summary>
    /// <param name="key">中文源文本。</param>
    /// <returns>当前语言文本。</returns>
    string this[string key] { get; }
}
