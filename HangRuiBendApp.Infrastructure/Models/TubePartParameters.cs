using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 管件工艺参数：集中保存单个零件的规格、弯曲工艺与送料补偿参数。
/// </summary>
public sealed class TubePartParameters : BindableBase
{
    /// <summary>加工程序文件路径。</summary>
    private string _programPath = @"C:/VTUBE/Parts/P342.5";

    /// <summary>管料半径。</summary>
    private double _tubeRadius = 419.25;

    /// <summary>管料壁厚。</summary>
    private double _wallThickness = 1.02;

    /// <summary>管料外径。</summary>
    private double _tubeDiameter = 17.48;

    /// <summary>目标弯曲角度（度）。</summary>
    private double _targetAngle = 180;

    /// <summary>零件序号。</summary>
    private int _partNumber = 6;

    /// <summary>已完成数量。</summary>
    private int _completedCount = 5;

    /// <summary>材质牌号。</summary>
    private string _material = string.Empty;

    /// <summary>弯曲模式描述，例如“弯曲”。</summary>
    private string _bendMode = "Bending";

    /// <summary>角度调整量（度）。</summary>
    private double _angleAdjustment;

    /// <summary>回弹角度（度）。</summary>
    private double _springbackAngle;

    /// <summary>回弹比例。</summary>
    private double _springbackRatio;

    /// <summary>弯曲速度。</summary>
    private double _bendSpeed = 100;

    /// <summary>加速度。</summary>
    private double _acceleration = 100;

    /// <summary>是否需要人工干预。</summary>
    private bool _operatorIntervention;

    /// <summary>管料长度补偿量。</summary>
    private double _tubeCompensation = -20;

    /// <summary>管料长度。</summary>
    private double _tubeLength;

    /// <summary>固定送料距离。</summary>
    private double _fixedFeedDistance;

    /// <summary>实际送料距离。</summary>
    private double _actualFeedDistance;

    /// <summary>长度公差。</summary>
    private double _lengthTolerance;

    /// <summary>初始位置。</summary>
    private double _initialPosition;

    /// <summary>预定位位置。</summary>
    private double _prePosition;

    /// <summary>回退送料量。</summary>
    private double _returnFeed;

    /// <summary>加工程序文件路径。</summary>
    public string ProgramPath
    {
        get => _programPath;
        set => SetProperty(ref _programPath, value);
    }

    /// <summary>管料半径。</summary>
    public double TubeRadius
    {
        get => _tubeRadius;
        set => SetProperty(ref _tubeRadius, value);
    }

    /// <summary>管料壁厚。</summary>
    public double WallThickness
    {
        get => _wallThickness;
        set => SetProperty(ref _wallThickness, value);
    }

    /// <summary>管料外径。</summary>
    public double TubeDiameter
    {
        get => _tubeDiameter;
        set => SetProperty(ref _tubeDiameter, value);
    }

    /// <summary>目标弯曲角度（度）。</summary>
    public double TargetAngle
    {
        get => _targetAngle;
        set => SetProperty(ref _targetAngle, value);
    }

    /// <summary>零件序号。</summary>
    public int PartNumber
    {
        get => _partNumber;
        set => SetProperty(ref _partNumber, value);
    }

    /// <summary>已完成数量。</summary>
    public int CompletedCount
    {
        get => _completedCount;
        set => SetProperty(ref _completedCount, value);
    }

    /// <summary>材质牌号。</summary>
    public string Material
    {
        get => _material;
        set => SetProperty(ref _material, value);
    }

    /// <summary>弯曲模式描述。</summary>
    public string BendMode
    {
        get => _bendMode;
        set => SetProperty(ref _bendMode, value);
    }

    /// <summary>角度调整量（度）。</summary>
    public double AngleAdjustment
    {
        get => _angleAdjustment;
        set => SetProperty(ref _angleAdjustment, value);
    }

    /// <summary>回弹角度（度）。</summary>
    public double SpringbackAngle
    {
        get => _springbackAngle;
        set => SetProperty(ref _springbackAngle, value);
    }

    /// <summary>回弹比例。</summary>
    public double SpringbackRatio
    {
        get => _springbackRatio;
        set => SetProperty(ref _springbackRatio, value);
    }

    /// <summary>弯曲速度。</summary>
    public double BendSpeed
    {
        get => _bendSpeed;
        set => SetProperty(ref _bendSpeed, value);
    }

    /// <summary>加速度。</summary>
    public double Acceleration
    {
        get => _acceleration;
        set => SetProperty(ref _acceleration, value);
    }

    /// <summary>是否需要人工干预。</summary>
    public bool OperatorIntervention
    {
        get => _operatorIntervention;
        set => SetProperty(ref _operatorIntervention, value);
    }

    /// <summary>管料长度补偿量。</summary>
    public double TubeCompensation
    {
        get => _tubeCompensation;
        set => SetProperty(ref _tubeCompensation, value);
    }

    /// <summary>管料长度。</summary>
    public double TubeLength
    {
        get => _tubeLength;
        set => SetProperty(ref _tubeLength, value);
    }

    /// <summary>固定送料距离。</summary>
    public double FixedFeedDistance
    {
        get => _fixedFeedDistance;
        set => SetProperty(ref _fixedFeedDistance, value);
    }

    /// <summary>实际送料距离。</summary>
    public double ActualFeedDistance
    {
        get => _actualFeedDistance;
        set => SetProperty(ref _actualFeedDistance, value);
    }

    /// <summary>长度公差。</summary>
    public double LengthTolerance
    {
        get => _lengthTolerance;
        set => SetProperty(ref _lengthTolerance, value);
    }

    /// <summary>初始位置。</summary>
    public double InitialPosition
    {
        get => _initialPosition;
        set => SetProperty(ref _initialPosition, value);
    }

    /// <summary>预定位位置。</summary>
    public double PrePosition
    {
        get => _prePosition;
        set => SetProperty(ref _prePosition, value);
    }

    /// <summary>回退送料量。</summary>
    public double ReturnFeed
    {
        get => _returnFeed;
        set => SetProperty(ref _returnFeed, value);
    }
}
