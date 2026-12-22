using System.Text.Json;

namespace HangRuiBendApp.Localization;

/// <summary>
/// 翻译文件校验结果。
/// </summary>
/// <param name="DuplicateStringKeys">重复的精确词条 Key。</param>
/// <param name="DuplicateTemplateKeys">重复的模板 Key。</param>
/// <param name="DuplicateGlossaryKeys">重复的技术词汇 Key。</param>
public sealed record TranslationValidationResult(
    IReadOnlyList<string> DuplicateStringKeys,
    IReadOnlyList<string> DuplicateTemplateKeys,
    IReadOnlyList<string> DuplicateGlossaryKeys)
{
    /// <summary>是否通过校验。</summary>
    public bool IsValid =>
        DuplicateStringKeys.Count == 0
        && DuplicateTemplateKeys.Count == 0
        && DuplicateGlossaryKeys.Count == 0;
}

/// <summary>
/// 翻译文件校验器：检测 strings / templates / glossary 中的重复 Key。
/// </summary>
public static class TranslationValidator
{
    /// <summary>
    /// 校验翻译 JSON 文本。
    /// </summary>
    /// <param name="json">翻译文件 JSON 内容。</param>
    /// <returns>校验结果。</returns>
    public static TranslationValidationResult Validate(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var duplicateStrings = CollectDuplicates(root, "strings", pair => GetPropertyString(pair, "key"));
        var duplicateTemplates = CollectDuplicates(root, "templates", pair => GetPropertyString(pair, "from"));
        var duplicateGlossary = CollectDuplicates(root, "glossary", pair => GetPropertyString(pair, "key"));

        return new TranslationValidationResult(duplicateStrings, duplicateTemplates, duplicateGlossary);
    }

    private static IReadOnlyList<string> CollectDuplicates(
        JsonElement root,
        string sectionName,
        Func<JsonElement, string> keySelector)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var duplicates = new HashSet<string>(StringComparer.Ordinal);

        if (!root.TryGetProperty(sectionName, out var section))
        {
            return Array.Empty<string>();
        }

        if (section.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in section.EnumerateObject())
            {
                RegisterKey(property.Name);
            }
        }
        else if (section.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in section.EnumerateArray())
            {
                RegisterKey(keySelector(item));
            }
        }

        return duplicates.OrderBy(item => item, StringComparer.Ordinal).ToList();

        void RegisterKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            if (!seen.Add(key))
            {
                duplicates.Add(key);
            }
        }
    }

    private static string GetPropertyString(JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out var property)
            && property.ValueKind == JsonValueKind.String)
        {
            return property.GetString() ?? string.Empty;
        }

        return string.Empty;
    }
}
