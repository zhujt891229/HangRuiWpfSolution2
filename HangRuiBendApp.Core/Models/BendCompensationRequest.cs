namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 推弯补偿计算输入：两次测量跨度 D1、D2、测量间距 L 与弯曲半径 R。
/// </summary>
public sealed class BendCompensationRequest
{
    /// <summary>第一次实测跨度 D1（mm）。</summary>
    public double D1 { get; init; }

    /// <summary>第二次实测跨度 D2（mm）。</summary>
    public double D2 { get; init; }

    /// <summary>两次测量截面之间的间距 L（mm）。</summary>
    public double MeasurementSpan { get; init; }

    /// <summary>弯曲半径 R（mm）。</summary>
    public double BendRadius { get; init; }
}
