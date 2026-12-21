using SqlSugar;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 配方数据库实体：关键字段单独列存，完整配方内容以 JSON 保存。
/// </summary>
[SugarTable("Recipes")]
public sealed class RecipeEntity
{
    /// <summary>配方标识，主键。</summary>
    [SugarColumn(IsPrimaryKey = true, Length = 100)]
    public string Id { get; set; } = string.Empty;

    /// <summary>配方名称。</summary>
    [SugarColumn(Length = 200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>弯曲模式。</summary>
    [SugarColumn(Length = 50)]
    public string BendMode { get; set; } = "推弯";

    /// <summary>完整配方 JSON。</summary>
    [SugarColumn(ColumnDataType = "TEXT")]
    public string PayloadJson { get; set; } = string.Empty;

    /// <summary>最近更新时间。</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
