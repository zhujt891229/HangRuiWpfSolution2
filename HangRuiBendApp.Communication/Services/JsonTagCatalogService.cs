using System.Text.Json;
using System.Text.Json.Serialization;
using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

public sealed class JsonTagCatalogService : ITagCatalogService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;

    public JsonTagCatalogService(string filePath)
    {
        _filePath = filePath;
        Options = Load();
    }

    public CommunicationOptions Options { get; private set; }

    public IReadOnlyList<TagDescriptor> Tags => Options.Tags;

    public void Reload()
    {
        Options = Load();
    }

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

    private static CommunicationOptions CreateDefault()
    {
        return new CommunicationOptions
        {
            Connection = new PlcConnectionSettings(),
            Tags = new List<TagDescriptor>
            {
                new()
                {
                    Name = "滑块行程Y1",
                    Address = "DB1.DBD20",
                    DataType = TagDataType.Real,
                    Access = TagAccess.Read,
                    Unit = "mm",
                    Scale = 1,
                    Description = "上模滑块实时位置"
                },
                new()
                {
                    Name = "X轴后挡料位置",
                    Address = "DB1.DBD24",
                    DataType = TagDataType.Real,
                    Access = TagAccess.Read,
                    Unit = "mm",
                    Scale = 1,
                    Description = "后挡料当前位置"
                },
                new()
                {
                    Name = "伺服使能",
                    Address = "DB1.DBX0.0",
                    DataType = TagDataType.Bit,
                    Access = TagAccess.ReadWrite,
                    Description = "伺服使能状态"
                },
                new()
                {
                    Name = "系统压力",
                    Address = "DB1.DBD28",
                    DataType = TagDataType.Real,
                    Access = TagAccess.Read,
                    Unit = "MPa",
                    Scale = 1,
                    Description = "液压系统当前压力"
                }
            }
        };
    }
}
