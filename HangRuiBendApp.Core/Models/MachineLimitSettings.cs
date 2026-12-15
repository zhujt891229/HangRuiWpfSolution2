namespace HangRuiBendApp.Core.Models;

public sealed class MachineLimitSettings
{
    public double MaxPressure { get; set; } = 25;

    public double MaxY1Position { get; set; } = 500;

    public double MaxXPosition { get; set; } = 2000;

    public double MaxBendAngle { get; set; } = 180;

    public double MaxAngleDeviation { get; set; } = 10;
}
