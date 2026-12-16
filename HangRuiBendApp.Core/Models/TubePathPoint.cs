namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 圆管路径上的一个采样点，描述管料中心线在该点的空间位置与所属工步。
/// </summary>
public sealed class TubePathPoint
{
    /// <summary>
    /// 创建一个路径点。
    /// </summary>
    /// <param name="x">X 坐标（mm）。</param>
    /// <param name="y">Y 坐标（mm）。</param>
    /// <param name="z">Z 坐标（mm）。</param>
    /// <param name="stepIndex">所属工步序号，0 表示起点。</param>
    /// <param name="label">该点的文字标识，例如“工步 1”“弯弧 1”。</param>
    public TubePathPoint(double x, double y, double z, int stepIndex, string label)
    {
        X = x;
        Y = y;
        Z = z;
        StepIndex = stepIndex;
        Label = label;
    }

    /// <summary>X 坐标（mm）。</summary>
    public double X { get; }

    /// <summary>Y 坐标（mm）。</summary>
    public double Y { get; }

    /// <summary>Z 坐标（mm）。</summary>
    public double Z { get; }

    /// <summary>所属工步序号，0 表示起点。</summary>
    public int StepIndex { get; }

    /// <summary>该点的文字标识。</summary>
    public string Label { get; }
}
