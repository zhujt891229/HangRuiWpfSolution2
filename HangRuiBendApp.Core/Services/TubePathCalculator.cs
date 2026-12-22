using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 圆管路径解算外观：把计算委托给当前几何策略。
/// 默认使用 U 型弯策略，保持既有调用方无需修改。
/// </summary>
public sealed class TubePathCalculator : ITubePathCalculator
{
    private readonly IBendGeometryStrategy _strategy;

    /// <summary>创建路径解算器。</summary>
    /// <param name="strategy">几何策略；为空时使用 U 型弯策略。</param>
    public TubePathCalculator(IBendGeometryStrategy? strategy = null)
    {
        _strategy = strategy ?? new UShapeBendGeometryStrategy();
    }

    /// <summary>当前使用的几何策略名称。</summary>
    public string StrategyName => _strategy.Name;

    /// <inheritdoc />
    public TubePathResult Calculate(BendRecipe recipe, double progress = 1.0)
    {
        return _strategy.Calculate(recipe, progress);
    }
}
