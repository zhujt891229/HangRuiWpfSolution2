using SqlSugar;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 配方数据库实体：配方参数分字段存储，工步等复杂内容以 JSON 保存。
/// </summary>
[SugarTable("Recipes")]
public sealed class RecipeEntity
{
    /// <summary>配方标识，主键。</summary>
    [SugarColumn(IsPrimaryKey = true, Length = 100)]
    public string Id { get; set; } = string.Empty;

    /// <summary>配方名称；数据库层由 IX_Recipes_Name 唯一索引保证唯一。</summary>
    [SugarColumn(Length = 200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>弯曲模式（英文存储值：Push Bending / Pull Bending）。</summary>
    [SugarColumn(Length = 50)]
    public string BendMode { get; set; } = "Push Bending";

    /// <summary>管件材质。</summary>
    [SugarColumn(Length = 100)]
    public string Material { get; set; } = string.Empty;

    /// <summary>管件总长（mm）。</summary>
    public double TotalLength { get; set; }

    /// <summary>管件直径（mm）。</summary>
    public double TubeDiameter { get; set; }

    /// <summary>管件壁厚（mm）。</summary>
    public double WallThickness { get; set; }

    /// <summary>折弯半径（mm）。</summary>
    public double BendRadius { get; set; }

    /// <summary>单侧腿长（mm）。</summary>
    public double LegLength { get; set; }

    /// <summary>弯曲弧长（mm）。</summary>
    public double BendArcLength { get; set; }

    /// <summary>推弯补偿测量间距 L（mm）。</summary>
    public double CompensationMeasurementSpan { get; set; }

    /// <summary>推弯补偿 D1（mm）。</summary>
    public double CompensationD1 { get; set; }

    /// <summary>推弯补偿 D2（mm）。</summary>
    public double CompensationD2 { get; set; }

    /// <summary>推弯补偿角度（度）。</summary>
    public double CompensationAngleDegrees { get; set; }

    /// <summary>额外推折长度（mm），保留兼容旧数据。</summary>
    public double PushStrokeCompensation { get; set; }

    /// <summary>推弯补偿（mm）：新增配方在推弯模式下计算并保存的补偿值。</summary>
    public double PushBendingCompensation { get; set; }

    /// <summary>推弯补偿是否已计算。</summary>
    public bool IsCompensationCalculated { get; set; }

    /// <summary>最近一次补偿计算时间。</summary>
    public DateTime? CompensationCalculatedAt { get; set; }

    /// <summary>工步等复杂内容 JSON。</summary>
    [SugarColumn(ColumnDataType = "TEXT")]
    public string PayloadJson { get; set; } = string.Empty;

    /// <summary>最近更新时间。</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
