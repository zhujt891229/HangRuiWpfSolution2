using System.Text.Json;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 基于 JSON 文件的限位参数服务：启动时读取配置文件，读取失败时回退到默认阈值。
/// </summary>
public sealed class JsonLimitSettingsService : ILimitSettingsService
{
    /// <summary>JSON 序列化配置：缩进输出且忽略大小写。</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 创建服务并立即加载限位配置。
    /// </summary>
    /// <param name="filePath">限位配置文件路径。</param>
    public JsonLimitSettingsService(string filePath)
    {
        Settings = Load(filePath);
    }

    /// <summary>当前生效的限位参数设置。</summary>
    public MachineLimitSettings Settings { get; }

    /// <summary>
    /// 从文件读取限位配置，文件缺失或内容损坏时返回默认参数。
    /// </summary>
    /// <param name="filePath">限位配置文件路径。</param>
    /// <returns>读取到的限位设置，或默认设置。</returns>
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
