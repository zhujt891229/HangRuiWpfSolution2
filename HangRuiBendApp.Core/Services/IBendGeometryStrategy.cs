using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 折弯几何策略：根据配方和成形进度生成圆管中心线路径。
/// </summary>
public interface IBendGeometryStrategy
{
    /// <summary>策略名称。</summary>
    string Name { get; }

    /// <summary>计算路径。</summary>
    /// <param name="recipe">折弯配方。</param>
    /// <param name="progress">成形进度，0~1。</param>
    /// <returns>路径结果。</returns>
    TubePathResult Calculate(BendRecipe recipe, double progress);
}
