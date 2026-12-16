using System.Numerics;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 圆管路径解算实现：把配方中的直段与折弯转换为圆管中心线轨迹。
/// 采用“整根管料始终存在、随进度逐渐弯曲”的成形模型，因此任意进度下管料总长保持不变。
/// </summary>
public sealed class TubePathCalculator : ITubePathCalculator
{
    /// <summary>
    /// 计算指定成形进度下的管料路径。
    /// </summary>
    /// <param name="recipe">折弯配方。</param>
    /// <param name="progress">成形进度，0 表示直管，1 表示完全折弯成形。</param>
    /// <returns>包含路径采样点与管料总长度的计算结果。</returns>
    public TubePathResult Calculate(BendRecipe recipe, double progress = 1.0)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var steps = recipe.Steps;
        if (steps.Count == 0)
        {
            return new TubePathResult(Array.Empty<TubePathPoint>(), 0);
        }

        var totalProgress = Math.Clamp(progress, 0.0, 1.0);

        // 当前各工步的折弯角度：按工序顺序推进，前面的弯先完成。
        var angles = DistributeProgress(steps, totalProgress);

        var radii = new double[steps.Count];
        var arcLengths = new double[steps.Count];
        for (var i = 0; i < steps.Count; i++)
        {
            radii[i] = ResolveBendRadius(recipe, steps[i]);
            arcLengths[i] = radii[i] * Math.Abs(angles[i]) * Math.PI / 180.0;
        }

        // 弯曲弧占用的材料长度由相邻两段直管各分担一半，保证管料总长不变。
        var segmentLengths = new double[steps.Count];
        for (var i = 0; i < steps.Count; i++)
        {
            var deduction = 0.0;
            if (i > 0)
            {
                deduction += arcLengths[i - 1] / 2.0;
            }

            if (Math.Abs(angles[i]) > 0.01)
            {
                deduction += arcLengths[i] / 2.0;
            }

            segmentLengths[i] = Math.Max(0, steps[i].SegmentLength - deduction);
        }

        var nodes = BuildPath(
            steps,
            angles,
            radii,
            arcLengths,
            segmentLengths,
            out var firstBendStartX,
            out var hasBend);
        AnchorFirstBend(
            nodes,
            steps.Sum(step => Math.Max(0, step.SegmentLength)),
            firstBendStartX,
            hasBend);

        var totalLength = nodes[^1].Distance;
        var points = new List<TubePathPoint>(nodes.Count);
        foreach (var node in nodes)
        {
            AddPoint(points, node);
        }

        return new TubePathResult(points, totalLength);
    }

    /// <summary>
    /// 把整体成形进度分配到各工步：按工步顺序依次消耗折弯角度预算，前面的弯先弯到位。
    /// </summary>
    /// <param name="steps">配方中的工步列表。</param>
    /// <param name="progress">整体成形进度，0~1。</param>
    /// <returns>与工步一一对应的当前折弯角度数组（单位：度）。</returns>
    private static double[] DistributeProgress(IReadOnlyList<BendProcessStep> steps, double progress)
    {
        var result = new double[steps.Count];
        var totalBend = steps.Sum(step => Math.Abs(step.BendAngle));
        if (totalBend <= 1e-6)
        {
            return result;
        }

        var budget = totalBend * progress;
        for (var i = 0; i < steps.Count && budget > 0; i++)
        {
            var magnitude = Math.Abs(steps[i].BendAngle);
            if (magnitude <= 1e-6)
            {
                continue;
            }

            var portion = Math.Min(budget, magnitude);
            result[i] = Math.Sign(steps[i].BendAngle) * portion;
            budget -= portion;
        }

        return result;
    }

    /// <summary>
    /// 依据各工步的当前角度生成路径节点：直段沿当前方向延伸，折弯段按圆弧细分采样。
    /// </summary>
    /// <param name="steps">配方中的工步列表。</param>
    /// <param name="angles">各工步当前折弯角度。</param>
    /// <param name="radii">各工步弯曲半径。</param>
    /// <param name="arcLengths">各工步弯弧弧长。</param>
    /// <param name="segmentLengths">各工步扣除弧长后的直段长度。</param>
    /// <param name="firstBendStartX">输出：第一个弯弧起点的 X 坐标（无弯折时为 0）。</param>
    /// <param name="hasBend">输出：路径中是否包含弯弧。</param>
    /// <returns>按行进顺序排列的路径节点列表。</returns>
    private static List<PathNode> BuildPath(
        IReadOnlyList<BendProcessStep> steps,
        double[] angles,
        double[] radii,
        double[] arcLengths,
        double[] segmentLengths,
        out float firstBendStartX,
        out bool hasBend)
    {
        var nodes = new List<PathNode>();
        var position = Vector3.Zero;
        var direction = Vector3.UnitX;
        var bendAxis = Vector3.UnitZ;
        var distance = 0.0;
        firstBendStartX = 0;
        hasBend = false;

        nodes.Add(new PathNode(position, 0, "起点", distance));

        for (var i = 0; i < steps.Count; i++)
        {
            var straight = segmentLengths[i];
            if (straight > 0)
            {
                position += direction * (float)straight;
                distance += straight;
                nodes.Add(new PathNode(position, i + 1, $"工步 {i + 1}", distance));
            }

            var angleDeg = angles[i];
            var radius = radii[i];
            if (Math.Abs(angleDeg) <= 0.01 || radius <= 0)
            {
                continue;
            }

            if (!hasBend)
            {
                firstBendStartX = position.X;
                hasBend = true;
            }

            var bendRad = (float)(angleDeg * Math.PI / 180.0);
            var side = bendRad >= 0 ? 1f : -1f;
            var inward = Vector3.Normalize(Vector3.Cross(bendAxis, direction)) * side;
            var center = position + inward * (float)radius;
            var startVector = position - center;
            var arcLength = arcLengths[i];
            var segmentCount = Math.Max(4, (int)Math.Ceiling(Math.Abs(angleDeg) / 10.0));

            for (var segment = 1; segment <= segmentCount; segment++)
            {
                var angle = bendRad * segment / segmentCount;
                var rotated = Vector3.Transform(startVector, Matrix4x4.CreateFromAxisAngle(bendAxis, angle));
                var arcPoint = center + rotated;
                var arcDistance = distance + arcLength * segment / segmentCount;
                nodes.Add(new PathNode(arcPoint, i + 1, $"弯弧 {i + 1}", arcDistance));
            }

            position = center + Vector3.Transform(
                startVector,
                Matrix4x4.CreateFromAxisAngle(bendAxis, bendRad));
            distance += arcLength;

            direction = Vector3.Normalize(
                Vector3.Transform(direction, Matrix4x4.CreateFromAxisAngle(bendAxis, bendRad)));

            if (Math.Abs(steps[i].RotationAngle) > 1e-6)
            {
                var rotationRad = (float)(steps[i].RotationAngle * Math.PI / 180.0);
                bendAxis = Vector3.Normalize(
                    Vector3.Transform(bendAxis, Matrix4x4.CreateFromAxisAngle(direction, rotationRad)));
            }
        }

        return nodes;
    }

    /// <summary>
    /// 把第一个折弯点固定在管料总长的中点位置，使折弯工位在场景中保持不动（管料向弯模收拢）。
    /// </summary>
    /// <param name="nodes">路径节点列表，将被就地平移。</param>
    /// <param name="totalMaterial">管料总长（各工步直段长度之和）。</param>
    /// <param name="firstBendStartX">第一个弯弧起点的 X 坐标。</param>
    /// <param name="hasBend">路径中是否包含弯弧。</param>
    private static void AnchorFirstBend(
        List<PathNode> nodes,
        double totalMaterial,
        float firstBendStartX,
        bool hasBend)
    {
        if (!hasBend || nodes.Count == 0 || totalMaterial <= 0)
        {
            return;
        }

        var offsetX = (float)(totalMaterial / 2.0 - firstBendStartX);
        if (Math.Abs(offsetX) < 1e-4)
        {
            return;
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            nodes[i] = node with { Position = node.Position + new Vector3(offsetX, 0, 0) };
        }
    }

    /// <summary>
    /// 获取工步使用的弯曲半径：优先取工步中配置的弯模半径，未配置时按管径估算。
    /// </summary>
    /// <param name="recipe">折弯配方。</param>
    /// <param name="step">当前工步。</param>
    /// <returns>弯曲半径（mm）。</returns>
    private static double ResolveBendRadius(BendRecipe recipe, BendProcessStep step)
    {
        if (step.ToolRadius > 0)
        {
            return step.ToolRadius;
        }

        return Math.Max(recipe.TubeDiameter * 1.5, 1);
    }

    /// <summary>
    /// 把路径节点转换为结果点，并去除与前一点重合的重复节点。
    /// </summary>
    /// <param name="points">结果点集合，将被追加。</param>
    /// <param name="node">待追加的路径节点。</param>
    private static void AddPoint(List<TubePathPoint> points, PathNode node)
    {
        var last = points.Count > 0 ? points[^1] : null;
        if (last is not null
            && Math.Abs(last.X - node.Position.X) < 1e-4
            && Math.Abs(last.Y - node.Position.Y) < 1e-4
            && Math.Abs(last.Z - node.Position.Z) < 1e-4)
        {
            return;
        }

        points.Add(new TubePathPoint(
            node.Position.X,
            node.Position.Y,
            node.Position.Z,
            node.StepIndex,
            node.Label));
    }

    /// <summary>
    /// 路径计算过程中的中间节点：记录空间位置、所属工步、文字标识与已走过的长度。
    /// </summary>
    /// <param name="Position">节点的空间位置（mm）。</param>
    /// <param name="StepIndex">所属工步序号，0 表示起点。</param>
    /// <param name="Label">节点文字标识。</param>
    /// <param name="Distance">从起点到该节点已走过的中心线长度（mm）。</param>
    private sealed record PathNode(Vector3 Position, int StepIndex, string Label, double Distance);
}
