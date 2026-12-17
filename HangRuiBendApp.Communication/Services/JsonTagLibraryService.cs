using System.Text.Json;
using System.Text.Json.Serialization;
using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

/// <summary>
/// 基于 taglibrary 目录的 JSON 点位资产库服务：
/// 加载 tags.all.json / groups.json / connections.json。
/// </summary>
public sealed class JsonTagLibraryService : ITagLibraryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _directory;

    /// <summary>
    /// 创建资产库服务。
    /// </summary>
    /// <param name="directory">taglibrary 目录路径。</param>
    public JsonTagLibraryService(string directory)
    {
        _directory = directory;
        Reload();
    }

    /// <summary>全量点位清单。</summary>
    public IReadOnlyList<TagDescriptor> Tags { get; private set; } = Array.Empty<TagDescriptor>();

    /// <summary>连接参数。</summary>
    public PlcConnectionSettings? Connection { get; private set; }

    /// <summary>分组清单。</summary>
    public IReadOnlyList<TagGroupInfo> Groups { get; private set; } = Array.Empty<TagGroupInfo>();

    /// <summary>按分组名称获取点位。</summary>
    /// <param name="group">分组名称。</param>
    /// <returns>该分组下的点位列表。</returns>
    public IReadOnlyList<TagDescriptor> GetTagsByGroup(string group)
    {
        return Tags.Where(tag => string.Equals(tag.Group, group, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>按名称查找点位。</summary>
    /// <param name="name">点位名称。</param>
    /// <returns>找到返回点位，否则返回 null。</returns>
    public TagDescriptor? Find(string name)
    {
        return Tags.FirstOrDefault(tag => string.Equals(tag.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>重新加载资产库文件。</summary>
    public void Reload()
    {
        var tagsPath = Path.Combine(_directory, "tags.all.json");
        var groupsPath = Path.Combine(_directory, "groups.json");
        var connectionsPath = Path.Combine(_directory, "connections.json");

        Tags = LoadJson<List<TagDescriptor>>(tagsPath) ?? new List<TagDescriptor>();
        Groups = LoadJson<List<TagGroupInfo>>(groupsPath) ?? new List<TagGroupInfo>();
        Connection = LoadJson<PlcConnectionSettings>(connectionsPath);
    }

    /// <summary>保存连接参数到 connections.json。</summary>
    /// <param name="settings">新的连接参数。</param>
    public void SaveConnection(PlcConnectionSettings settings)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "connections.json");
        File.WriteAllText(path, JsonSerializer.Serialize(settings, JsonOptions));
        Connection = settings;
    }

    /// <summary>
    /// 读取 JSON 文件；文件不存在或格式错误时返回默认值。
    /// </summary>
    /// <typeparam name="T">目标类型。</typeparam>
    /// <param name="path">文件路径。</param>
    /// <returns>反序列化结果或默认值。</returns>
    private static T? LoadJson<T>(string path) where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
