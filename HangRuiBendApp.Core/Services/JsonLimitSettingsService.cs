using System.Text.Json;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public sealed class JsonLimitSettingsService : ILimitSettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public JsonLimitSettingsService(string filePath)
    {
        Settings = Load(filePath);
    }

    public MachineLimitSettings Settings { get; }

    private static MachineLimitSettings Load(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                var json = File.ReadAllText(filePath);
                var loaded = JsonSerializer.Deserialize<MachineLimitSettings>(json, SerializerOptions);
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch (Exception)
        {
            // 配置文件损坏时回退到默认阈值。
        }

        return new MachineLimitSettings();
    }
}
