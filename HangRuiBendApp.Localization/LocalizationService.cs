using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HangRuiBendApp.Localization;

/// <summary>本地化服务实现：源码与存储基准为英文，读取内嵌英译中词典，仅在中文界面按需翻译并持久化语言选择。</summary>
public sealed class LocalizationService : ILocalizationService
{
    /// <summary>中文语言代码。</summary>
    public const string Chinese = "zh-CN";

    /// <summary>英文语言代码。</summary>
    public const string English = "en-US";

    /// <summary>语言设置文件路径。</summary>
    private readonly string _settingsPath;

    /// <summary>英译中精确词典。</summary>
    private readonly Dictionary<string, string> _chinese;

    /// <summary>英译中模板规则，按声明顺序匹配。</summary>
    private readonly List<TemplateRule> _templates;

    /// <summary>技术词汇表（按词长降序），用于点位名称等未逐条收录文本的兜底翻译。</summary>
    private readonly List<KeyValuePair<string, string>> _glossary;

    /// <summary>当前语言代码（默认英文，面向以英语为主的用户群体）。</summary>
    private string _currentLanguage = English;

    /// <summary>创建本地化服务并读取已保存语言。</summary>
    /// <param name="settingsPath">语言设置文件路径；为空时使用运行目录 ui-settings.json。</param>
    public LocalizationService(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(AppContext.BaseDirectory, "ui-settings.json");
        Languages = new[]
        {
            new LanguageOption(English, "English"),
            new LanguageOption(Chinese, "Chinese")
        };

        LoadTranslations(out _chinese, out _templates, out _glossary);
        LoadLanguage();
        ApplyCulture();
    }

    /// <summary>当前语言代码。</summary>
    public string CurrentLanguage => _currentLanguage;

    /// <summary>当前是否为英文界面。</summary>
    public bool IsEnglish => string.Equals(_currentLanguage, English, StringComparison.OrdinalIgnoreCase);

    /// <summary>可选语言列表。</summary>
    public IReadOnlyList<LanguageOption> Languages { get; }

    /// <summary>语言切换时触发。</summary>
    public event EventHandler? LanguageChanged;

    /// <summary>切换界面语言并持久化。</summary>
    /// <param name="languageCode">语言代码。</param>
    public void SetLanguage(string languageCode)
    {
        var normalized = Languages.Any(option => string.Equals(option.Code, languageCode, StringComparison.OrdinalIgnoreCase))
            ? Languages.First(option => string.Equals(option.Code, languageCode, StringComparison.OrdinalIgnoreCase)).Code
            : English;

        if (string.Equals(normalized, _currentLanguage, StringComparison.Ordinal))
        {
            return;
        }

        _currentLanguage = normalized;
        ApplyCulture();
        SaveLanguage();
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>把当前语言同步到线程与默认区域文化，确保日期控件等系统文本一致。</summary>
    private void ApplyCulture()
    {
        try
        {
            var culture = new CultureInfo(_currentLanguage);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }
        catch (Exception)
        {
            // 无效区域文化时忽略，沿用系统默认。
        }
    }

    /// <summary>把英文源文本翻译为当前语言文本；英文界面直接返回源文本。</summary>
    /// <param name="text">英文源文本。</param>
    /// <returns>当前语言文本；无匹配时返回原文。</returns>
    public string Translate(string text) => IsEnglish ? text : TranslateToChinese(text);

    /// <summary>
    /// 翻译结构化消息（日志正文、报警描述等）：只做精确词典与模板匹配，
    /// 模板参数原样保留，不使用词汇表兜底，避免误译配方名、用户名等自由业务数据。
    /// </summary>
    /// <param name="text">英文消息文本。</param>
    /// <returns>当前语言消息；英文界面或模板未命中时返回原文。</returns>
    public string TranslateMessage(string text) => IsEnglish ? text : TranslateMessageToChinese(text);

    /// <summary>把英文源文本按英译中词典与模板翻译为中文。</summary>
    /// <param name="text">英文源文本。</param>
    /// <returns>中文文本；无匹配时返回原文。</returns>
    private string TranslateToChinese(string text)
    {
        if (string.IsNullOrEmpty(text) || !ContainsLatin(text))
        {
            return text;
        }

        return TranslateCore(text, 0);
    }

    /// <summary>把英文结构化消息按模板翻译为中文并保留参数原值。</summary>
    /// <param name="text">英文消息文本。</param>
    /// <returns>中文消息；无匹配模板时返回原文。</returns>
    private string TranslateMessageToChinese(string text)
    {
        if (string.IsNullOrEmpty(text) || !ContainsLatin(text))
        {
            return text;
        }

        if (_chinese.TryGetValue(text, out var exact))
        {
            return exact;
        }

        foreach (var rule in _templates)
        {
            var match = rule.Regex.Match(text);
            if (!match.Success)
            {
                continue;
            }

            return Regex.Replace(rule.Translation, @"\{(\d+)\}", replacement =>
            {
                var index = int.Parse(replacement.Groups[1].Value);
                return index < match.Groups.Count ? match.Groups[index + 1].Value : replacement.Value;
            });
        }

        return text;
    }

    /// <summary>索引器：供按键查询使用。</summary>
    /// <param name="key">英文源文本。</param>
    /// <returns>当前语言文本。</returns>
    public string this[string key] => Translate(key);

    /// <summary>执行精确词典与模板翻译。</summary>
    /// <param name="text">待翻译文本。</param>
    /// <param name="depth">递归深度，防止模板参数循环。</param>
    /// <returns>翻译结果。</returns>
    private string TranslateCore(string text, int depth)
    {
        if (_chinese.TryGetValue(text, out var exact))
        {
            return exact;
        }

        foreach (var rule in _templates)
        {
            var match = rule.Regex.Match(text);
            if (!match.Success)
            {
                continue;
            }

            return Regex.Replace(rule.Translation, @"\{(\d+)\}", replacement =>
            {
                var index = int.Parse(replacement.Groups[1].Value);
                if (index >= match.Groups.Count)
                {
                    return replacement.Value;
                }

                var value = match.Groups[index + 1].Value;
                return depth < 2 ? TranslateCore(value, depth + 1) : value;
            });
        }

        return ApplyGlossary(text);
    }

    /// <summary>按技术词汇表对未收录文本做兜底翻译。</summary>
    /// <param name="text">待翻译文本。</param>
    /// <returns>替换词汇后的文本。</returns>
    private string ApplyGlossary(string text)
    {
        var result = text;
        foreach (var pair in _glossary)
        {
            var key = pair.Key;
            if (Regex.IsMatch(key, @"^[A-Za-z0-9][A-Za-z0-9 ._-]*$"))
            {
                // 纯英文术语按词边界匹配，避免把 Up/Set/Main 等短词误嵌入 Setup/Startup 等单词内部
                result = Regex.Replace(
                    result,
                    @"(?<![A-Za-z0-9])" + Regex.Escape(key) + @"(?![A-Za-z0-9])",
                    pair.Value,
                    RegexOptions.IgnoreCase);
            }
            else if (result.Contains(key, StringComparison.Ordinal))
            {
                result = result.Replace(key, pair.Value, StringComparison.Ordinal);
            }
        }

        return result;
    }

    /// <summary>加载内嵌英译中词典资源。</summary>
    /// <param name="strings">精确词典。</param>
    /// <param name="templates">模板规则。</param>
    /// <param name="glossary">技术词汇表。</param>
    private static void LoadTranslations(
        out Dictionary<string, string> strings,
        out List<TemplateRule> templates,
        out List<KeyValuePair<string, string>> glossary)
    {
        strings = new Dictionary<string, string>(StringComparer.Ordinal);
        templates = new List<TemplateRule>();
        glossary = new List<KeyValuePair<string, string>>();

        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("Translations.zh-CN.json", StringComparison.OrdinalIgnoreCase));
        if (resourceName is null)
        {
            return;
        }

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return;
        }

        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();

        var validation = TranslationValidator.Validate(json);
        if (!validation.IsValid)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Duplicate keys in translation file: strings=[{string.Join(", ", validation.DuplicateStringKeys)}], " +
                $"templates=[{string.Join(", ", validation.DuplicateTemplateKeys)}], " +
                $"glossary=[{string.Join(", ", validation.DuplicateGlossaryKeys)}]");
        }

        var data = JsonSerializer.Deserialize<TranslationFile>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        if (data is null)
        {
            return;
        }

        foreach (var pair in data.Strings)
        {
            strings[pair.Key] = pair.Value;
        }

        foreach (var item in data.Templates)
        {
            if (!string.IsNullOrEmpty(item.From) && item.From.Contains("{0}", StringComparison.Ordinal))
            {
                templates.Add(new TemplateRule(item.From, item.To));
            }
        }

        glossary.AddRange(data.Glossary
            .Where(pair => !string.IsNullOrEmpty(pair.Key))
            .OrderByDescending(pair => pair.Key.Length));
    }

    /// <summary>从设置文件加载当前语言。</summary>
    private void LoadLanguage()
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return;
            }

            var json = File.ReadAllText(_settingsPath);
            var settings = JsonSerializer.Deserialize<LanguageSettings>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (settings is not null && !string.IsNullOrWhiteSpace(settings.Language))
            {
                var match = Languages.FirstOrDefault(option =>
                    string.Equals(option.Code, settings.Language, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    _currentLanguage = match.Code;
                }
            }
        }
        catch (Exception)
        {
            // 设置文件损坏时沿用默认英文。
        }
    }

    /// <summary>把当前语言写入设置文件。</summary>
    private void SaveLanguage()
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(new LanguageSettings
            {
                Language = _currentLanguage
            }, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception)
        {
            // 忽略设置写入失败，不影响当前会话使用。
        }
    }

    /// <summary>判断字符串是否包含英文字母（英文源文本才需要进入英译中流程）。</summary>
    /// <param name="text">待检测文本。</param>
    /// <returns>包含英文字母返回 true。</returns>
    internal static bool ContainsLatin(string text)
    {
        foreach (var ch in text)
        {
            if (ch >= 'A' && ch <= 'Z' || ch >= 'a' && ch <= 'z')
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>英译中模板规则。</summary>
    private sealed class TemplateRule
    {
        /// <summary>用于匹配英文动态文本的正则。</summary>
        public Regex Regex { get; }

        /// <summary>中文输出模板，使用 {0}、{1} 等占位。</summary>
        public string Translation { get; }

        /// <summary>创建模板规则。</summary>
        /// <param name="template">含 {n} 占位的英文模板。</param>
        /// <param name="translation">含 {n} 占位的中文模板。</param>
        public TemplateRule(string template, string translation)
        {
            Translation = translation;
            var pattern = new System.Text.StringBuilder("^");
            for (var index = 0; index < template.Length; index++)
            {
                if (template[index] == '{')
                {
                    var close = template.IndexOf('}', index + 1);
                    if (close > index + 1)
                    {
                        pattern.Append("(.+?)");
                        index = close;
                        continue;
                    }
                }

                pattern.Append(Regex.Escape(template[index].ToString()));
            }

            pattern.Append('$');
            Regex = new Regex(pattern.ToString(), RegexOptions.Singleline | RegexOptions.Compiled);
        }
    }

    /// <summary>翻译资源文件结构。</summary>
    private sealed class TranslationFile
    {
        /// <summary>精确词典。</summary>
        public Dictionary<string, string> Strings { get; set; } = new();

        /// <summary>模板列表。</summary>
        public List<TemplateFileItem> Templates { get; set; } = new();

        /// <summary>技术词汇表。</summary>
        public Dictionary<string, string> Glossary { get; set; } = new();
    }

    /// <summary>模板词条。</summary>
    private sealed class TemplateFileItem
    {
        /// <summary>英文模板。</summary>
        public string From { get; set; } = string.Empty;

        /// <summary>中文模板。</summary>
        public string To { get; set; } = string.Empty;
    }

    /// <summary>语言设置文件结构。</summary>
    private sealed class LanguageSettings
    {
        /// <summary>语言代码。</summary>
        public string Language { get; set; } = English;
    }
}
