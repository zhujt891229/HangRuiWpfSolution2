using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

public sealed class TubePartParameters : BindableBase
{
    private string _programPath = @"C:/VTUBE/Parts/P342.5";
    private double _tubeRadius = 419.25;
    private double _wallThickness = 1.02;
    private double _tubeDiameter = 17.48;
    private double _targetAngle = 180;
    private int _partNumber = 6;
    private int _completedCount = 5;
    private string _material = string.Empty;
    private string _bendMode = "弯曲";
    private double _angleAdjustment;
    private double _springbackAngle;
    private double _springbackRatio;
    private double _bendSpeed = 100;
    private double _acceleration = 100;
    private bool _operatorIntervention;
    private double _tubeCompensation = -20;
    private double _tubeLength;
    private double _fixedFeedDistance;
    private double _actualFeedDistance;
    private double _lengthTolerance;
    private double _initialPosition;
    private double _prePosition;
    private double _returnFeed;

    public string ProgramPath
    {
        get => _programPath;
        set => SetProperty(ref _programPath, value);
    }

    public double TubeRadius
    {
        get => _tubeRadius;
        set => SetProperty(ref _tubeRadius, value);
    }

    public double WallThickness
    {
        get => _wallThickness;
        set => SetProperty(ref _wallThickness, value);
    }

    public double TubeDiameter
    {
        get => _tubeDiameter;
        set => SetProperty(ref _tubeDiameter, value);
    }

    public double TargetAngle
    {
        get => _targetAngle;
        set => SetProperty(ref _targetAngle, value);
    }

    public int PartNumber
    {
        get => _partNumber;
        set => SetProperty(ref _partNumber, value);
    }

    public int CompletedCount
    {
        get => _completedCount;
        set => SetProperty(ref _completedCount, value);
    }

    public string Material
    {
        get => _material;
        set => SetProperty(ref _material, value);
    }

    public string BendMode
    {
        get => _bendMode;
        set => SetProperty(ref _bendMode, value);
    }

    public double AngleAdjustment
    {
        get => _angleAdjustment;
        set => SetProperty(ref _angleAdjustment, value);
    }

    public double SpringbackAngle
    {
        get => _springbackAngle;
        set => SetProperty(ref _springbackAngle, value);
    }

    public double SpringbackRatio
    {
        get => _springbackRatio;
        set => SetProperty(ref _springbackRatio, value);
    }

    public double BendSpeed
    {
        get => _bendSpeed;
        set => SetProperty(ref _bendSpeed, value);
    }

    public double Acceleration
    {
        get => _acceleration;
        set => SetProperty(ref _acceleration, value);
    }

    public bool OperatorIntervention
    {
        get => _operatorIntervention;
        set => SetProperty(ref _operatorIntervention, value);
    }

    public double TubeCompensation
    {
        get => _tubeCompensation;
        set => SetProperty(ref _tubeCompensation, value);
    }

    public double TubeLength
    {
        get => _tubeLength;
        set => SetProperty(ref _tubeLength, value);
    }

    public double FixedFeedDistance
    {
        get => _fixedFeedDistance;
        set => SetProperty(ref _fixedFeedDistance, value);
    }

    public double ActualFeedDistance
    {
        get => _actualFeedDistance;
        set => SetProperty(ref _actualFeedDistance, value);
    }

    public double LengthTolerance
    {
        get => _lengthTolerance;
        set => SetProperty(ref _lengthTolerance, value);
    }

    public double InitialPosition
    {
        get => _initialPosition;
        set => SetProperty(ref _initialPosition, value);
    }

    public double PrePosition
    {
        get => _prePosition;
        set => SetProperty(ref _prePosition, value);
    }

    public double ReturnFeed
    {
        get => _returnFeed;
        set => SetProperty(ref _returnFeed, value);
    }
}
