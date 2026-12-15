namespace HangRuiBendApp.Core.Models;

public sealed class BendProcessStep : ObservableObject
{
    private int _stepNo;
    private double _segmentLength;
    private double _bendAngle;
    private double _rotationAngle;
    private double _toolRadius;
    private double _compensation;

    public int StepNo
    {
        get => _stepNo;
        set => SetProperty(ref _stepNo, value);
    }

    public double SegmentLength
    {
        get => _segmentLength;
        set => SetProperty(ref _segmentLength, value);
    }

    public double BendAngle
    {
        get => _bendAngle;
        set => SetProperty(ref _bendAngle, value);
    }

    public double RotationAngle
    {
        get => _rotationAngle;
        set => SetProperty(ref _rotationAngle, value);
    }

    public double ToolRadius
    {
        get => _toolRadius;
        set => SetProperty(ref _toolRadius, value);
    }

    public double Compensation
    {
        get => _compensation;
        set => SetProperty(ref _compensation, value);
    }

    public BendProcessStep Clone()
    {
        return new BendProcessStep
        {
            StepNo = StepNo,
            SegmentLength = SegmentLength,
            BendAngle = BendAngle,
            RotationAngle = RotationAngle,
            ToolRadius = ToolRadius,
            Compensation = Compensation
        };
    }
}
