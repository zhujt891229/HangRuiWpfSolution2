namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 设备运行限位参数，用于对下发到 PLC 的指令做安全校验。
/// </summary>
public sealed class MachineLimitSettings
{
    /// <summary>允许的最大压力值。</summary>
    public double MaxPressure { get; set; } = 25;

    /// <summary>滑块（Y1 轴）允许到达的最大位置。</summary>
    public double MaxY1Position { get; set; } = 500;

    /// <summary>送料轴允许到达的最大位置。</summary>
    public double MaxXPosition { get; set; } = 2000;

    /// <summary>允许的最大折弯角度（度）。</summary>
    public double MaxBendAngle { get; set; } = 180;

    /// <summary>允许的最大角度偏差（度），超出则判定为异常。</summary>
    public double MaxAngleDeviation { get; set; } = 10;
}
