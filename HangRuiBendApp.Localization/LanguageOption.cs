namespace HangRuiBendApp.Localization;

/// <summary>界面语言选项。</summary>
/// <param name="Code">语言代码，如 zh-CN、en-US。</param>
/// <param name="DisplayName">语言名称。</param>
public sealed record LanguageOption(string Code, string DisplayName);
