namespace HangRuiBendApp.Communication.Models;

/// <summary>
/// 点位分组统计信息，用于画面分栏和订阅选择。
/// </summary>
public sealed class TagGroupInfo
{
    /// <summary>分组名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>分组内点位总数。</summary>
    public int Count { get; set; }

    /// <summary>位类型点位数量。</summary>
    public int BitCount { get; set; }

    /// <summary>浮点类型点位数量。</summary>
    public int RealCount { get; set; }

    /// <summary>整数类型点位数量。</summary>
    public int IntCount { get; set; }

    /// <summary>允许写入的点位数量。</summary>
    public int WriteCount { get; set; }
}
