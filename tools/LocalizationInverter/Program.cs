using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// 用法：
//   LocalizationInverter invert  <repoRoot>
//   LocalizationInverter analyze <repoRoot>
//   LocalizationInverter replace <repoRoot>
// 以 en-US.json（中文->英文）为权威对照表，反转生成 zh-CN.json（英文->中文），
// 并把源码中的中文源文本替换为英文源文本。

var mode = args.Length > 0 ? args[0] : "analyze";
var repoRoot = args.Length > 1 ? args[1] : Directory.GetCurrentDirectory();
var enPath = Path.Combine(repoRoot, "HangRuiBendApp.Localization", "Translations", "en-US.json");
var zhPath = Path.Combine(repoRoot, "HangRuiBendApp.Localization", "Translations", "zh-CN.json");

var enJson = File.ReadAllText(enPath, Encoding.UTF8);
using var doc = JsonDocument.Parse(enJson);
var root = doc.RootElement;

var strings = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var p in root.GetProperty("strings").EnumerateObject())
{
    strings[p.Name] = p.Value.GetString() ?? string.Empty;
}

var templates = new List<(string From, string To)>();
foreach (var item in root.GetProperty("templates").EnumerateArray())
{
    templates.Add((item.GetProperty("from").GetString() ?? string.Empty,
                   item.GetProperty("to").GetString() ?? string.Empty));
}

var glossary = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var p in root.GetProperty("glossary").EnumerateObject())
{
    glossary[p.Name] = p.Value.GetString() ?? string.Empty;
}

// 构建中->英最长优先短语表
var zhToEn = new List<(string Zh, string En)>();
void AddPhrase(string zh, string en)
{
    if (string.IsNullOrWhiteSpace(zh) || string.IsNullOrWhiteSpace(en)) return;
    if (zh == en) return;
    // 去掉占位符后的纯中文片段也可作为短语
    zhToEn.Add((zh, en));
}

foreach (var kv in strings) AddPhrase(kv.Key, kv.Value);
foreach (var kv in glossary) AddPhrase(kv.Key, kv.Value);
// 模板：把 {0}/{1} 拆成片段映射（按位置对齐）
foreach (var (from, to) in templates)
{
    var fromParts = Regex.Split(from, @"(\{\d+\})");
    var toParts = Regex.Split(to, @"(\{\d+\})");
    if (fromParts.Length == toParts.Length)
    {
        for (var i = 0; i < fromParts.Length; i++)
        {
            if (!fromParts[i].StartsWith('{'))
            {
                AddPhrase(fromParts[i], toParts[i]);
            }
        }
    }
}

zhToEn = zhToEn
    .Where(x => Regex.IsMatch(x.Zh, @"[\u4e00-\u9fff]"))
    .OrderByDescending(x => x.Zh.Length)
    .ThenByDescending(x => x.En.Length)
    .ToList();

var phraseDict = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var (zh, en) in zhToEn)
{
    phraseDict.TryAdd(zh, en);
}

if (mode == "invert")
{
    // 反转生成英文->中文词典
    var invStrings = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var kv in strings)
    {
        if (!string.IsNullOrWhiteSpace(kv.Value) && !invStrings.ContainsKey(kv.Value))
        {
            invStrings[kv.Value] = kv.Key;
        }
    }

    var invTemplates = new List<object>();
    foreach (var (from, to) in templates)
    {
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to)) continue;
        invTemplates.Add(new { from = to, to = from });
    }

    var invGlossary = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var kv in glossary)
    {
        if (!string.IsNullOrWhiteSpace(kv.Value) && !invGlossary.ContainsKey(kv.Value))
        {
            invGlossary[kv.Value] = kv.Key;
        }
    }

    var outObj = new
    {
        strings = invStrings,
        templates = invTemplates,
        glossary = invGlossary
    };
    File.WriteAllText(zhPath, JsonSerializer.Serialize(outObj, new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    }), new UTF8Encoding(false));
    Console.WriteLine($"invert: strings={invStrings.Count} templates={invTemplates.Count} glossary={invGlossary.Count} -> {zhPath}");
    return;
}

if (mode == "json")
{
    var jsonFiles = new[]
    {
        "HangRuiBendApp/plctags.json",
        "HangRuiBendApp/taglibrary/groups.json",
        "HangRuiBendApp/taglibrary/tags.all.json"
    };
    var textFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "name", "description", "comment", "group", "unit", "winccType", "connection"
    };
    var jsonExact = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["P2IO表"] = "P2 IO Table",
        ["P1IO表"] = "P1 IO Table",
        ["固定平台"] = "Fixed Platform",
        ["电棍筒"] = "Electric Roller Drum",
        ["测量气缸控制"] = "Measurement Cylinder Control",
        ["上料气缸控制"] = "Loading Cylinder Control",
        ["弯管机半弯支撑手动控制反馈"] = "Tube Bender Half-bend Support Manual Control Feedback",
        ["XYB气缸"] = "XYB Cylinder",
        ["操作信号"] = "Operation Signals",
        ["大升降平台伺服"] = "Large Lifting Platform Servo",
        ["大升降平台"] = "Large Lifting Platform",
        ["弯曲数值"] = "Bend Values",
        ["使能"] = "Enable",
        ["V型定位伺服"] = "V-positioning Servo",
        ["原点信号"] = "Home Signals",
        ["弯管机原点设定"] = "Tube Bender Home Setting",
        ["小升降平台"] = "Small Lifting Platform",
        ["编码器"] = "Encoder",
        ["弯曲后私服手动控制反馈"] = "Post-bend Servo Manual Control Feedback",
        ["测量伺服手动控制反馈"] = "Measurement Servo Manual Control Feedback",
        ["测量反馈"] = "Measurement Feedback",
        ["助推轴"] = "Boost Axis",
        ["弯管机速度位置"] = "Tube Bender Speed And Position",
        ["左右横移"] = "Left/Right Transfer",
        ["任务"] = "Tasks",
        ["二进制变量"] = "Binary",
        ["32-位浮点数 IEEE 754"] = "32-bit IEEE 754 Float",
        ["64-位浮点数 IEEE 754"] = "64-bit IEEE 754 Float",
        ["无符号的 32 位值"] = "Unsigned 32-bit Value",
        ["有符号的 16 位值"] = "Signed 16-bit Value"
    };
    foreach (var (zh, en) in new[]
             {
                 ("V型", "V-type"),
                 ("料测Front端", "Loading Front End"),
                 ("料测Rear端", "Loading Rear End"),
                 ("回火", "Tempering"),
                 ("反转", "Reverse"),
                 ("正转", "Forward"),
                 ("支持", "Support"),
                 ("碰撞", "Collision"),
                 ("中继控制", "Relay Control"),
                 ("件", "pcs")
             })
    {
        phraseDict[zh] = en;
    }

    foreach (var rel in jsonFiles)
    {
        var path = Path.Combine(repoRoot, rel);
        if (!File.Exists(path)) continue;
        var node = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8));
        var before = 0;
        var after = 0;
        ConvertJsonNode(node, textFields, jsonExact, strings, phraseDict, ref before, ref after);
        File.WriteAllText(path, node!.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }), new UTF8Encoding(false));
        Console.WriteLine($"json {rel}: cnBefore={before} cnAfter={after}");
    }
    return;
}

static void ConvertJsonNode(
    JsonNode? node,
    HashSet<string> textFields,
    Dictionary<string, string> jsonExact,
    Dictionary<string, string> strings,
    Dictionary<string, string> phraseDict,
    ref int before,
    ref int after)
{
    switch (node)
    {
        case JsonObject obj:
            foreach (var kv in obj.ToList())
            {
                if (kv.Value is JsonValue val && textFields.Contains(kv.Key) && val.TryGetValue<string>(out var s))
                {
                    var cnB = Regex.Matches(s, @"[\u4e00-\u9fff]").Count;
                    before += cnB;
                    var rep = jsonExact.TryGetValue(s, out var exactGroup) ? exactGroup
                        : strings.TryGetValue(s, out var exact) ? exact
                        : ReplacePhrases(s, phraseDict);
                    after += Regex.Matches(rep, @"[\u4e00-\u9fff]").Count;
                    obj[kv.Key] = rep;
                }
                else
                {
                    ConvertJsonNode(kv.Value, textFields, jsonExact, strings, phraseDict, ref before, ref after);
                }
            }
            break;
        case JsonArray arr:
            foreach (var item in arr)
            {
                ConvertJsonNode(item, textFields, jsonExact, strings, phraseDict, ref before, ref after);
            }
            break;
    }
}

// 收集需要处理的源码文件
var srcDirs = new[]
{
    "HangRuiBendApp", "HangRuiBendApp.Core", "HangRuiBendApp.Infrastructure",
    "HangRuiBendApp.Communication", "HangRuiBendApp.Localization",
    "HangRuiBendApp.Modules.Bending", "HangRuiBendApp.Visualization"
};
var files = srcDirs
    .SelectMany(d => Directory.EnumerateFiles(Path.Combine(repoRoot, d), "*.*", SearchOption.AllDirectories))
    .Where(f => (f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
                && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
    .OrderBy(f => f)
    .ToList();

var totalCodeCn = 0;
var replacedCn = 0;
var leftoverFiles = new List<string>();

foreach (var file in files)
{
    var text = File.ReadAllText(file, Encoding.UTF8);
    var outText = ConvertFile(text, file, phraseDict, strings, templates, out var cnCodeBefore, out var cnCodeAfter);
    totalCodeCn += cnCodeBefore;
    replacedCn += cnCodeBefore - cnCodeAfter;
    if (cnCodeAfter > 0)
    {
        leftoverFiles.Add($"{Path.GetRelativePath(repoRoot, file)}: {cnCodeAfter}");
    }

    if (mode == "replace" && outText != text)
    {
        File.WriteAllText(file, outText, new UTF8Encoding(false));
    }
}

Console.WriteLine($"mode={mode} files={files.Count} totalCodeCnChars={totalCodeCn} replacedCnChars={replacedCn} coverage={(totalCodeCn == 0 ? 0 : replacedCn * 100.0 / totalCodeCn):F1}%");
Console.WriteLine($"leftoverFiles={leftoverFiles.Count}");
foreach (var line in leftoverFiles.Take(80)) Console.WriteLine("  " + line);
if (leftoverFiles.Count > 80) Console.WriteLine($"  ... and {leftoverFiles.Count - 80} more");

static string ConvertFile(
    string text,
    string file,
    Dictionary<string, string> phraseDict,
    Dictionary<string, string> strings,
    List<(string From, string To)> templates,
    out int cnCodeBefore,
    out int cnCodeAfter)
{
    if (file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
    {
        return ConvertCs(text, phraseDict, strings, templates, out cnCodeBefore, out cnCodeAfter);
    }
    var commentCn = Regex.Matches(text, @"<!--.*?-->", RegexOptions.Singleline)
        .Cast<Match>().Sum(m => Regex.Matches(m.Value, @"[\u4e00-\u9fff]").Count);
    cnCodeBefore = Regex.Matches(text, @"[\u4e00-\u9fff]").Count - commentCn;
    return ConvertXaml(text, phraseDict, strings, templates, out cnCodeAfter);
}

static string ReplacePhrases(string s, Dictionary<string, string> phraseDict)
{
    //  longest-match-first over phrases containing Chinese characters
    var result = new StringBuilder();
    var i = 0;
    while (i < s.Length)
    {
        string? matched = null;
        string? rep = null;
        var maxLen = Math.Min(80, s.Length - i);
        for (var len = maxLen; len >= 1; len--)
        {
            var candidate = s.Substring(i, len);
            if (phraseDict.TryGetValue(candidate, out var value) && Regex.IsMatch(candidate, @"[\u4e00-\u9fff]"))
            {
                matched = candidate;
                rep = value;
                break;
            }
        }
        if (matched is not null)
        {
            result.Append(rep);
            i += matched.Length;
            continue;
        }
        result.Append(s[i]);
        i++;
    }
    return result.ToString();
}

static string ConvertCs(string text, Dictionary<string, string> phraseDict, Dictionary<string, string> strings, List<(string From, string To)> templates, out int cnCodeBefore, out int cnCodeAfter)
{
    var sb = new StringBuilder();
    var cnComment = 0;
    var cnCode = 0;
    var i = 0;
    while (i < text.Length)
    {
        // 行注释：保持中文不动（注释不属于存储/展示）
        if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '/')
        {
            var end = text.IndexOf('\n', i);
            if (end < 0) end = text.Length;
            cnComment += Regex.Matches(text.Substring(i, end - i), @"[\u4e00-\u9fff]").Count;
            sb.Append(text, i, end - i);
            i = end;
            continue;
        }
        // 块注释
        if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '*')
        {
            var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
            end = end < 0 ? text.Length : end + 2;
            cnComment += Regex.Matches(text.Substring(i, end - i), @"[\u4e00-\u9fff]").Count;
            sb.Append(text, i, end - i);
            i = end;
            continue;
        }

        // 字符串字面量（含 $ @ 前缀）
        var isInterp = false;
        var isVerbatim = false;
        var start = i;
        var j = i;
        if (j < text.Length && text[j] == '$') { isInterp = true; j++; }
        if (j < text.Length && text[j] == '@') { isVerbatim = true; j++; }
        if (j < text.Length && text[j] == '$') { isInterp = true; j++; }
        if (j < text.Length && text[j] == '"')
        {
            // 三引号
            if (j + 2 < text.Length && text[j + 1] == '"' && text[j + 2] == '"')
            {
                var close = text.IndexOf("\"\"\"", j + 3, StringComparison.Ordinal);
                close = close < 0 ? text.Length : close + 3;
                var raw = text.Substring(start, close - start);
                cnCode += Regex.Matches(raw, @"[\u4e00-\u9fff]").Count;
                sb.Append(ReplaceLiteralContent(raw, start, isInterp, isVerbatim, phraseDict, strings, templates));
                i = close;
                continue;
            }
            j++;
            var content = new StringBuilder();
            var closed = false;
            while (j < text.Length)
            {
                if (isVerbatim)
                {
                    if (text[j] == '"' && j + 1 < text.Length && text[j + 1] == '"')
                    {
                        content.Append("\"\"");
                        j += 2;
                        continue;
                    }
                    if (text[j] == '"') { closed = true; break; }
                    content.Append(text[j]);
                    j++;
                }
                else
                {
                    // 插值表达式 { ... } 内允许嵌套引号，整体跳过，避免提前终止字面量
                    if (isInterp && text[j] == '{')
                    {
                        var depth = 1;
                        var k = j + 1;
                        var inExprStr = false;
                        var inExprVerbatim = false;
                        while (k < text.Length && depth > 0)
                        {
                            var c = text[k];
                            if (inExprStr)
                            {
                                if (inExprVerbatim)
                                {
                                    if (c == '"' && k + 1 < text.Length && text[k + 1] == '"') { k += 2; continue; }
                                    if (c == '"') { inExprStr = false; inExprVerbatim = false; }
                                }
                                else
                                {
                                    if (c == '\\') { k += 2; continue; }
                                    if (c == '"') inExprStr = false;
                                }
                            }
                            else if (c == '"')
                            {
                                inExprStr = true;
                                inExprVerbatim = k > 0 && text[k - 1] == '@';
                            }
                            else if (c == '{') depth++;
                            else if (c == '}') depth--;
                            k++;
                        }
                        content.Append(text, j, k - j);
                        j = k;
                        continue;
                    }
                    if (text[j] == '\\' && j + 1 < text.Length)
                    {
                        content.Append(text[j]).Append(text[j + 1]);
                        j += 2;
                        continue;
                    }
                    if (text[j] == '"') { closed = true; break; }
                    content.Append(text[j]);
                    j++;
                }
            }
            var endIdx = closed ? j + 1 : j;
            var whole = text.Substring(start, endIdx - start);
            cnCode += Regex.Matches(whole, @"[\u4e00-\u9fff]").Count;
            sb.Append(ReplaceLiteralContent(whole, start, isInterp, isVerbatim, phraseDict, strings, templates));
            i = endIdx;
            continue;
        }

        if (text[i] >= 0x4e00 && text[i] <= 0x9fff) cnCode++;
        sb.Append(text[i]);
        i++;
    }
    cnCodeBefore = cnCode;
    cnCodeAfter = Regex.Matches(sb.ToString(), @"[\u4e00-\u9fff]").Count - cnComment;
    return sb.ToString();
}

static string ReplaceLiteralContent(string literal, int _start, bool isInterp, bool isVerbatim, Dictionary<string, string> phraseDict, Dictionary<string, string> strings, List<(string From, string To)> templates)
{
    if (!Regex.IsMatch(literal, @"[\u4e00-\u9fff]")) return literal;

    var prefixLen = 0;
    while (prefixLen < literal.Length && (literal[prefixLen] == '$' || literal[prefixLen] == '@')) prefixLen++;
    var prefix = literal.Substring(0, prefixLen);
    var quoteLen = literal.Length > prefixLen && literal[prefixLen] == '"' ? (literal.Length >= prefixLen + 3 && literal[prefixLen + 1] == '"' && literal[prefixLen + 2] == '"' ? 3 : 1) : 0;
    if (quoteLen == 0) return literal;
    var suffix = literal.EndsWith("\"\"\"") ? "\"\"\"" : "\"";
    var body = literal.Substring(prefixLen + quoteLen, literal.Length - prefixLen - quoteLen - suffix.Length);

    // 提取插值表达式（含嵌套引号/花括号）为保护符，避免模板正则与转义破坏表达式语法
    var holes = new List<string>();
    var protectedBody = new StringBuilder();
    var i = 0;
    while (i < body.Length)
    {
        if (isInterp && body[i] == '{')
        {
            var depth = 1;
            var j = i + 1;
            var inExprStr = false;
            var inExprVerbatim = false;
            while (j < body.Length && depth > 0)
            {
                var c = body[j];
                if (inExprStr)
                {
                    if (inExprVerbatim)
                    {
                        if (c == '"' && j + 1 < body.Length && body[j + 1] == '"') { j += 2; continue; }
                        if (c == '"') { inExprStr = false; inExprVerbatim = false; }
                    }
                    else
                    {
                        if (c == '\\') { j += 2; continue; }
                        if (c == '"') inExprStr = false;
                    }
                }
                else if (c == '"')
                {
                    inExprStr = true;
                    inExprVerbatim = j > 0 && body[j - 1] == '@';
                }
                else if (c == '{') depth++;
                else if (c == '}') depth--;
                j++;
            }
            var expr = body.Substring(i, j - i);
            holes.Add(ReplacePhrases(expr, phraseDict));
            protectedBody.Append("\uE000").Append(holes.Count - 1).Append("\uE001");
            i = j;
            continue;
        }
        if (!isVerbatim && body[i] == '\\' && i + 1 < body.Length)
        {
            protectedBody.Append(body, i, 2);
            i += 2;
            continue;
        }
        if (isVerbatim && body[i] == '"' && i + 1 < body.Length && body[i + 1] == '"')
        {
            protectedBody.Append("\"\"");
            i += 2;
            continue;
        }
        protectedBody.Append(body[i]);
        i++;
    }
    var normalized = protectedBody.ToString();

    string content;
    if (holes.Count == 0 && strings.TryGetValue(body, out var exact))
    {
        content = exact;
    }
    else
    {
        var holeIndexes = new List<int>();
        var forTemplate = Regex.Replace(normalized, "\uE000(\\d+)\uE001", m =>
        {
            var idx = int.Parse(m.Groups[1].Value);
            var pos = holeIndexes.Count;
            holeIndexes.Add(idx);
            return "{" + pos + "}";
        });
        string? matched = null;
        foreach (var (from, to) in templates)
        {
            if (Regex.Matches(from, @"\{\d+\}").Count != holeIndexes.Count) continue;
            if (BuildTemplateRegex(from).Match(forTemplate).Success)
            {
                matched = to;
                break;
            }
        }
        var candidate = matched is not null
            ? Regex.Replace(matched, @"\{(\d+)\}", m =>
            {
                var idx = int.Parse(m.Groups[1].Value);
                return idx < holeIndexes.Count ? "\uE000" + holeIndexes[idx] + "\uE001" : m.Value;
            })
            : null;
        content = candidate is not null && !Regex.IsMatch(candidate, @"\{\d+\}")
            ? candidate
            : ReplacePhrases(normalized, phraseDict);
    }

    var escaped = EscapeCSharp(content, isVerbatim);
    var restored = Regex.Replace(escaped, "\uE000(\\d+)\uE001", m => holes[int.Parse(m.Groups[1].Value)]);
    return prefix + new string('"', quoteLen) + restored + suffix;
}

static Regex BuildTemplateRegex(string template)
{
    var sb = new StringBuilder("^");
    foreach (Match m in Regex.Matches(template, @"\{\d+\}|[^{]+"))
    {
        if (m.Value.StartsWith('{'))
        {
            sb.Append("(.+?)");
        }
        else
        {
            sb.Append(Regex.Escape(m.Value));
        }
    }
    sb.Append("$");
    return new Regex(sb.ToString(), RegexOptions.Singleline);
}

static string EscapeCSharp(string s, bool verbatim)
{
    if (verbatim) return s.Replace("\"", "\"\"");
    return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
}

static string ConvertXaml(string text, Dictionary<string, string> phraseDict, Dictionary<string, string> strings, List<(string From, string To)> templates, out int cnCodeAfter)
{
    // 保护 XML 注释（注释不属于存储/展示文本）
    var comments = new List<string>();
    text = Regex.Replace(text, @"<!--.*?-->", m =>
    {
        comments.Add(m.Value);
        return "\uE002" + (comments.Count - 1) + "\uE003";
    }, RegexOptions.Singleline);

    // 属性文本：Attribute="...."（不含 MarkupExtension {..} 的按纯文本替换）
    var attrRegex = new Regex(@"(\s[\w:]+="")([^""]*)([""])");
    text = attrRegex.Replace(text, m =>
    {
        var val = m.Groups[2].Value;
        if (!Regex.IsMatch(val, @"[\u4e00-\u9fff]")) return m.Value;
        var rep = ReplaceXamlText(val, phraseDict, strings, templates);
        return m.Groups[1].Value + EscapeXamlAttr(rep) + m.Groups[3].Value;
    });

    // 元素文本：<Tag>中文</Tag>
    var elemRegex = new Regex(@"(>)([^<>]*[\u4e00-\u9fff][^<>]*)(<)");
    text = elemRegex.Replace(text, m =>
    {
        var val = m.Groups[2].Value;
        var rep = ReplaceXamlText(val, phraseDict, strings, templates);
        return m.Groups[1].Value + rep + m.Groups[3].Value;
    });

    cnCodeAfter = Regex.Matches(text, @"[\u4e00-\u9fff]").Count;
    return Regex.Replace(text, "\uE002(\\d+)\uE003", m => comments[int.Parse(m.Groups[1].Value)]);
}

static string ReplaceXamlText(string val, Dictionary<string, string> phraseDict, Dictionary<string, string> strings, List<(string From, string To)> templates)
{
    if (strings.TryGetValue(val, out var exact)) return exact;
    // 保护 MarkupExtension / 绑定
    var protectedVal = Regex.Replace(val, @"\{[^{}]+\}", m => "\uE000" + m.Value + "\uE001");
    var replaced = ReplacePhrases(protectedVal, phraseDict);
    return Regex.Replace(replaced, "\uE000([^\uE001]+)\uE001", "$1");
}

static string EscapeXamlAttr(string s) => s.Replace("&", "&amp;").Replace("\"", "&quot;").Replace("<", "&lt;").Replace(">", "&gt;");
