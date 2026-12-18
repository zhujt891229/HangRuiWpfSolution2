namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 一个折弯工步：描述管料在该工步中的直段长度、折弯角度、旋转角度、弯曲半径与补偿量。
/// </summary>
public sealed class BendProcessStep : ObservableObject
{
    /// <summary>工步序号，从 1 开始递增，用于界面排序与路径分段标记。</summary>
    private int _stepNo;

    /// <summary>本工步直段长度（mm）。</summary>
    private double _segmentLength;

    /// <summary>本工步的折弯角度（度），正值为逆时针方向折弯，0 表示本工步不折弯。</summary>
    private double _bendAngle;

    /// <summary>本工步相对上一工步绕管料轴线的旋转角度（度），用于空间立体折弯。</summary>
    private double _rotationAngle;

    /// <summary>本工步使用的弯曲半径（mm），即弯模半径。</summary>
    private double _toolRadius;

    /// <summary>本工步的尺寸补偿量（mm），用于抵消回弹与变形误差；推弯模式下保存额外推折长度。</summary>
    private double _compensation;

    /// <summary>工步序号。</summary>
    public int StepNo
    {
        get => _stepNo;
        set => SetProperty(ref _stepNo, value);
    }

    /// <summary>本工步直段长度（mm）。</summary>
    public double SegmentLength
    {
        get => _segmentLength;
        set => SetProperty(ref _segmentLength, value);
    }

    /// <summary>本工步的折弯角度（度）。</summary>
    public double BendAngle
    {
        get => _bendAngle;
        set => SetProperty(ref _bendAngle, value);
    }

    /// <summary>本工步的旋转角度（度）。</summary>
    public double RotationAngle
    {
        get => _rotationAngle;
        set => SetProperty(ref _rotationAngle, value);
    }

    /// <summary>本工步使用的弯曲半径（mm）。</summary>
    public double ToolRadius
    {
        get => _toolRadius;
        set => SetProperty(ref _toolRadius, value);
    }

    /// <summary>本工步的尺寸补偿量（mm）；推弯模式下保存额外推折长度。</summary>
    public double Compensation
    {
        get => _compensation;
        set => SetProperty(ref _compensation, value);
    }

    /// <summary>
    /// 创建当前工步的副本，用于编辑配方时先复制再修改，避免直接改动原配方。
    /// </summary>
    /// <returns>包含相同参数的新工步实例。</returns>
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
