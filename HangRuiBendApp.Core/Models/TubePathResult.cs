namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 圆管路径计算结果，包含路径采样点序列与管料总长度。
/// </summary>
public sealed class TubePathResult
{
    /// <summary>
    /// 创建一个路径计算结果。
    /// </summary>
    /// <param name="points">路径采样点序列。</param>
    /// <param name="totalLength">管料总长度（mm）。</param>
    public TubePathResult(IReadOnlyList<TubePathPoint> points, double totalLength)
    {
        Points = points;
        TotalLength = totalLength;
    }

    /// <summary>路径采样点序列。</summary>
    public IReadOnlyList<TubePathPoint> Points { get; }

    /// <summary>管料总长度（mm）。</summary>
    public double TotalLength { get; }

    /// <summary>路径线段数量，等于采样点数减一。</summary>
    public int SegmentCount => Math.Max(0, Points.Count - 1);

    /// <summary>当前管料末端（最后一个采样点）；路径为空时为 null。</summary>
    public TubePathPoint? CurrentHead => Points.Count > 0 ? Points[^1] : null;
}
