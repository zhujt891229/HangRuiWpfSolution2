using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 圆管路径解算服务：根据折弯配方和成形进度计算管料中心线轨迹。
/// </summary>
public interface ITubePathCalculator
{
    /// <summary>
    /// 计算指定进度下的管料路径。
    /// </summary>
    /// <param name="recipe">折弯配方。</param>
    /// <param name="progress">成形进度，0 表示直管，1 表示完全成形。</param>
    /// <returns>包含路径采样点与总长度的计算结果。</returns>
    TubePathResult Calculate(BendRecipe recipe, double progress = 1.0);
}
