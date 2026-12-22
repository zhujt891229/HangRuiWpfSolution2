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
