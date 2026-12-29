namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 弯曲模式英文存储值定义与历史值规范化：源码与数据库统一以英文为基准
/// （Push Bending / Pull Bending），仅迁移历史中文数据时做一次性映射。
/// </summary>
public static class BendModeStorage
{
    /// <summary>推弯的英文存储值。</summary>
    public const string PushBending = "Push Bending";

    /// <summary>拉弯的英文存储值。</summary>
    public const string PullBending = "Pull Bending";

    /// <summary>把历史中文值规范化为英文存储值；英文值或未知值原样返回。</summary>
    /// <param name="source">数据库或业务层弯曲模式。</param>
    /// <returns>英文存储值。</returns>
    public static string ToStored(string? source) => source?.Trim() switch
    {
        "推弯" => PushBending,
        "拉弯" => PullBending,
        _ => source ?? string.Empty
    };

    /// <summary>读取时的兼容规范化：统一返回英文值。</summary>
    /// <param name="stored">数据库弯曲模式。</param>
    /// <returns>英文弯曲模式。</returns>
    public static string FromStored(string? stored) => ToStored(stored);
}
