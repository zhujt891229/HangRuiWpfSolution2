namespace HangRuiBendApp.Core.Models;

public sealed class TubePathResult
{
    public TubePathResult(IReadOnlyList<TubePathPoint> points, double totalLength)
    {
        Points = points;
        TotalLength = totalLength;
    }

    public IReadOnlyList<TubePathPoint> Points { get; }

    public double TotalLength { get; }

    public int SegmentCount => Math.Max(0, Points.Count - 1);

    public TubePathPoint? CurrentHead => Points.Count > 0 ? Points[^1] : null;
}
