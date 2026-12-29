using System.Text.Json;
using System.Text.Json.Serialization;
using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

/// <summary>
/// 基于 JSON 文件的点位目录服务：加载通信配置，文件缺失或格式错误时使用内置默认配置。
/// </summary>
public sealed class JsonTagCatalogService : ITagCatalogService
{
    /// <summary>JSON 序列化配置：忽略大小写，并允许枚举以字符串形式读写。</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>通信配置文件的存放路径。</summary>
    private readonly string _filePath;

    /// <summary>
    /// 创建服务并立即加载配置。
    /// </summary>
    /// <param name="filePath">通信配置文件路径。</param>
    public JsonTagCatalogService(string filePath)
    {
        _filePath = filePath;
        Options = Load();
    }

    /// <summary>完整的通信配置（连接参数 + 点位目录）。</summary>
    public CommunicationOptions Options { get; private set; }

    /// <summary>已配置的点位清单。</summary>
    public IReadOnlyList<TagDescriptor> Tags => Options.Tags;

    /// <summary>重新加载配置文件中的通信配置。</summary>
    public void Reload()
    {
        Options = Load();
    }

    /// <summary>
    /// 读取配置文件；文件缺失或 JSON 格式错误时返回默认配置。
    /// </summary>
    /// <returns>加载到的通信配置。</returns>
    private CommunicationOptions Load()
    {
        if (!File.Exists(_filePath))
        {
            return CreateDefault();
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<CommunicationOptions>(json, JsonOptions) ?? CreateDefault();
        }
        catch (JsonException)
        {
            return CreateDefault();
        }
    }

    /// <summary>
    /// 创建内置默认通信配置：包含滑块行程、X 轴后挡料、伺服使能与系统压力四个基础点位。
    /// </summary>
    /// <returns>默认通信配置。</returns>
    private static CommunicationOptions CreateDefault()
    {
        return new CommunicationOptions
        {
            Connection = new PlcConnectionSettings(),
            Tags = new List<TagDescriptor>
            {
                new()
                {
                    Name = "Ram Stroke Y1",
                    Address = "DB1.DBD20",
                    DataType = TagDataType.Real,
                    Access = TagAccess.Read,
                    Unit = "mm",
                    Scale = 1,
                    Description = "Upper die ram live position"
                },
                new()
                {
                    Name = "X-axis Backgauge Position",
                    Address = "DB1.DBD24",
                    DataType = TagDataType.Real,
                    Access = TagAccess.Read,
                    Unit = "mm",
                    Scale = 1,
                    Description = "Rear backgauge current position"
                },
                new()
                {
                    Name = "Servo Enable",
                    Address = "DB1.DBX0.0",
                    DataType = TagDataType.Bit,
                    Access = TagAccess.ReadWrite,
                    Description = "Servo EnableStatus"
                },
                new()
                {
                    Name = "System Pressure",
                    Address = "DB1.DBD28",
                    DataType = TagDataType.Real,
                    Access = TagAccess.Read,
                    Unit = "MPa",
                    Scale = 1,
                    Description = "Hydraulic system current pressure"
                }
            }
        };
    }
}
