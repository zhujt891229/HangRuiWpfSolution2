namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 折弯配方：描述一次加工任务的管料规格、材质、总长以及工步列表。
/// </summary>
public sealed class BendRecipe : ObservableObject
{
    /// <summary>配方唯一标识，创建时自动生成。</summary>
    private string _id = Guid.NewGuid().ToString("N");

    /// <summary>配方名称，用于在界面列表中区分不同任务。</summary>
    private string _name = string.Empty;

    /// <summary>管料外径（mm）。</summary>
    private double _tubeDiameter;

    /// <summary>管料壁厚（mm）。</summary>
    private double _wallThickness;

    /// <summary>管料材质牌号，例如 Q235。</summary>
    private string _material = string.Empty;

    /// <summary>管料总长（mm）。</summary>
    private double _totalLength;

    /// <summary>弯曲模式：推弯或拉弯。</summary>
    private string _bendMode = "Push Bending";

    /// <summary>折弯半径（mm）。</summary>
    private double _bendRadius;

    /// <summary>单侧腿长（mm）。</summary>
    private double _legLength;

    /// <summary>弯曲弧长（mm）。</summary>
    private double _bendArcLength;

    /// <summary>推弯补偿计算输入的第一次实测跨度 D1（mm）。</summary>
    private double _compensationD1;

    /// <summary>推弯补偿计算输入的第二次实测跨度 D2（mm）。</summary>
    private double _compensationD2;

    /// <summary>推弯补偿计算输入的测量间距 L（mm）。</summary>
    private double _compensationMeasurementSpan;

    /// <summary>推弯补偿计算输入的弯曲半径 R（mm）。</summary>
    private double _compensationBendRadius;

    /// <summary>计算得到的角度补偿（度）。</summary>
    private double _compensationAngleDegrees;

    /// <summary>计算得到的额外推折长度（mm），保留兼容旧数据。</summary>
    private double _pushStrokeCompensation;

    /// <summary>保存的推弯补偿（mm）。</summary>
    private double _pushBendingCompensation;

    /// <summary>当前配方补偿结果是否有效。</summary>
    private bool _isCompensationCalculated;

    /// <summary>最近一次补偿计算时间。</summary>
    private DateTime? _compensationCalculatedAt;

    /// <summary>该配方包含的折弯工步集合。</summary>
    private List<BendProcessStep> _steps = new();

    /// <summary>配方唯一标识。</summary>
    public string Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    /// <summary>配方名称。</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>管料外径（mm）。</summary>
    public double TubeDiameter
    {
        get => _tubeDiameter;
        set => SetProperty(ref _tubeDiameter, value);
    }

    /// <summary>管料壁厚（mm）。</summary>
    public double WallThickness
    {
        get => _wallThickness;
        set => SetProperty(ref _wallThickness, value);
    }

    /// <summary>管料材质牌号。</summary>
    public string Material
    {
        get => _material;
        set => SetProperty(ref _material, value);
    }

    /// <summary>管料总长（mm）。</summary>
    public double TotalLength
    {
        get => _totalLength;
        set => SetProperty(ref _totalLength, value);
    }

    /// <summary>弯曲模式：推弯或拉弯。</summary>
    public string BendMode
    {
        get => _bendMode;
        set => SetProperty(ref _bendMode, value);
    }

    /// <summary>折弯半径（mm）。</summary>
    public double BendRadius
    {
        get => _bendRadius;
        set => SetProperty(ref _bendRadius, value);
    }

    /// <summary>单侧腿长（mm）。</summary>
    public double LegLength
    {
        get => _legLength;
        set => SetProperty(ref _legLength, value);
    }

    /// <summary>弯曲弧长（mm）。</summary>
    public double BendArcLength
    {
        get => _bendArcLength;
        set => SetProperty(ref _bendArcLength, value);
    }

    /// <summary>推弯补偿计算输入的第一次实测跨度 D1（mm）。</summary>
    public double CompensationD1
    {
        get => _compensationD1;
        set => SetProperty(ref _compensationD1, value);
    }

    /// <summary>推弯补偿计算输入的第二次实测跨度 D2（mm）。</summary>
    public double CompensationD2
    {
        get => _compensationD2;
        set => SetProperty(ref _compensationD2, value);
    }

    /// <summary>推弯补偿计算输入的测量间距 L（mm）。</summary>
    public double CompensationMeasurementSpan
    {
        get => _compensationMeasurementSpan;
        set => SetProperty(ref _compensationMeasurementSpan, value);
    }

    /// <summary>推弯补偿计算输入的弯曲半径 R（mm）。</summary>
    public double CompensationBendRadius
    {
        get => _compensationBendRadius;
        set => SetProperty(ref _compensationBendRadius, value);
    }

    /// <summary>计算得到的角度补偿（度）。</summary>
    public double CompensationAngleDegrees
    {
        get => _compensationAngleDegrees;
        set => SetProperty(ref _compensationAngleDegrees, value);
    }

    /// <summary>计算得到的额外推折长度（mm），保留兼容旧数据。</summary>
    public double PushStrokeCompensation
    {
        get => _pushStrokeCompensation;
        set => SetProperty(ref _pushStrokeCompensation, value);
    }

    /// <summary>保存的推弯补偿（mm）。</summary>
    public double PushBendingCompensation
    {
        get => _pushBendingCompensation;
        set => SetProperty(ref _pushBendingCompensation, value);
    }

    /// <summary>当前配方补偿结果是否有效。</summary>
    public bool IsCompensationCalculated
    {
        get => _isCompensationCalculated;
        set => SetProperty(ref _isCompensationCalculated, value);
    }

    /// <summary>最近一次补偿计算时间。</summary>
    public DateTime? CompensationCalculatedAt
    {
        get => _compensationCalculatedAt;
        set => SetProperty(ref _compensationCalculatedAt, value);
    }

    /// <summary>该配方包含的折弯工步集合。</summary>
    public List<BendProcessStep> Steps
    {
        get => _steps;
        set => SetProperty(ref _steps, value);
    }

    /// <summary>
    /// 创建配方的深拷贝（含各工步副本），用于编辑配方时先复制再修改。
    /// </summary>
    /// <returns>包含相同参数的新配方实例。</returns>
    public BendRecipe Clone()
    {
        return new BendRecipe
        {
            Id = Id,
            Name = Name,
            TubeDiameter = TubeDiameter,
            WallThickness = WallThickness,
            Material = Material,
            TotalLength = TotalLength,
            BendMode = BendMode,
            BendRadius = BendRadius,
            LegLength = LegLength,
            BendArcLength = BendArcLength,
            CompensationD1 = CompensationD1,
            CompensationD2 = CompensationD2,
            CompensationMeasurementSpan = CompensationMeasurementSpan,
            CompensationBendRadius = CompensationBendRadius,
            CompensationAngleDegrees = CompensationAngleDegrees,
            PushStrokeCompensation = PushStrokeCompensation,
            PushBendingCompensation = PushBendingCompensation,
            IsCompensationCalculated = IsCompensationCalculated,
            CompensationCalculatedAt = CompensationCalculatedAt,
            Steps = Steps.Select(step => step.Clone()).ToList()
        };
    }
}
