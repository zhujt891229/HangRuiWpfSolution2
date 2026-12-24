using System.Windows;

namespace HangRuiBendApp.Localization;

/// <summary>
/// 静态文本资源字典管理器：按语言替换 ResourceDictionary，配合 DynamicResource 实现实时切换。
/// 动态消息仍由 LocalizationManager 负责。
/// </summary>
public static class ResourceDictionaryManager
{
    private const string DictionaryPrefix = "/Resources/Strings.";
    private static bool _hooked;
    private static bool _fontSizeHooked;
    private static ResourceDictionary? _fontSizeDictionary;

    /// <summary>
    /// 初始化资源字典语言，并订阅语言切换事件。
    /// </summary>
    /// <param name="service">本地化服务。</param>
    public static void Initialize(ILocalizationService service)
    {
        ApplyLanguage(service.CurrentLanguage);

        if (_hooked)
        {
            return;
        }

        service.LanguageChanged += (_, _) => ApplyLanguage(service.CurrentLanguage);
        _hooked = true;
    }

    /// <summary>
    /// 初始化最小字号，并订阅字号切换事件。
    /// </summary>
    /// <param name="service">最小字体服务。</param>
    public static void Initialize(IFontSizeService service)
    {
        ApplyMinFontSize(service.MinFontSize);

        if (_fontSizeHooked)
        {
            return;
        }

        service.FontSizeChanged += (_, _) => ApplyMinFontSize(service.MinFontSize);
        _fontSizeHooked = true;
    }

    /// <summary>
    /// 应用最小字号：把小于最小字号的档位统一抬升到最小字号，实时生效。
    /// </summary>
    /// <param name="minFontSize">当前最小字号（13 或 15）。</param>
    public static void ApplyMinFontSize(int minFontSize)
    {
        if (Application.Current is null)
        {
            return;
        }

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        if (_fontSizeDictionary is not null)
        {
            dictionaries.Remove(_fontSizeDictionary);
        }

        var dictionary = new ResourceDictionary();
        foreach (var baseSize in new[] { 11, 12, 13, 14 })
        {
            dictionary[$"FontSize{baseSize}"] = (double)Math.Max(baseSize, minFontSize);
        }

        _fontSizeDictionary = dictionary;
        dictionaries.Insert(0, dictionary);
    }

    /// <summary>
    /// 应用指定语言的静态文本资源字典。
    /// </summary>
    /// <param name="languageCode">语言代码。</param>
    public static void ApplyLanguage(string languageCode)
    {
        if (Application.Current is null)
        {
            return;
        }

        var fileName = string.Equals(languageCode, LocalizationService.English, StringComparison.OrdinalIgnoreCase)
            ? "Strings.en-US.xaml"
            : "Strings.zh-CN.xaml";

        var uri = new Uri(
            $"pack://application:,,,/HangRuiBendApp.Localization;component/Resources/{fileName}",
            UriKind.Absolute);

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            var source = dictionaries[index].Source?.OriginalString ?? string.Empty;
            if (source.Contains(DictionaryPrefix, StringComparison.OrdinalIgnoreCase))
            {
                dictionaries.RemoveAt(index);
            }
        }

        dictionaries.Insert(0, new ResourceDictionary { Source = uri });
    }
}
