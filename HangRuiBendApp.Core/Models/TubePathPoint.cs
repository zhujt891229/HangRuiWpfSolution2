namespace HangRuiBendApp.Core.Models;

public sealed class TubePathPoint
{
    public TubePathPoint(double x, double y, double z, int stepIndex, string label)
    {
        X = x;
        Y = y;
        Z = z;
        StepIndex = stepIndex;
        Label = label;
    }

    public double X { get; }

    public double Y { get; }

    public double Z { get; }

    public int StepIndex { get; }

    public string Label { get; }
}
