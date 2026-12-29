using System.Numerics;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// U 型弯几何策略：两条等长腿 + 180° 弯弧，弯弧起点固定在弯模工位。
/// </summary>
public sealed class UShapeBendGeometryStrategy : IBendGeometryStrategy
{
    /// <inheritdoc />
    public string Name => "U-Bend";

    /// <inheritdoc />
    public TubePathResult Calculate(BendRecipe recipe, double progress)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var steps = recipe.Steps;
        if (steps.Count == 0)
        {
            return new TubePathResult(Array.Empty<TubePathPoint>(), 0);
        }

        var totalProgress = Math.Clamp(progress, 0.0, 1.0);
        var angles = DistributeProgress(steps, totalProgress);
        var radii = new double[steps.Count];
        var arcLengths = new double[steps.Count];

        for (var i = 0; i < steps.Count; i++)
        {
            radii[i] = ResolveBendRadius(recipe, steps[i]);
            arcLengths[i] = radii[i] * Math.Abs(angles[i]) * Math.PI / 180.0;
        }

        var segmentLengths = new double[steps.Count];
        for (var i = 0; i < steps.Count; i++)
        {
            segmentLengths[i] = Math.Max(0, steps[i].SegmentLength);
        }

        var nodes = BuildPath(steps, angles, radii, arcLengths, segmentLengths);

        var firstStepEndX = segmentLengths[0];
        var anchorX = recipe.TotalLength > 0
            ? recipe.TotalLength / 2.0
            : firstStepEndX;
        AnchorBendStart(nodes, anchorX, firstStepEndX);

        var points = new List<TubePathPoint>(nodes.Count);
        foreach (var node in nodes)
        {
            AddPoint(points, node);
        }

        return new TubePathResult(points, nodes[^1].Distance);
    }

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

    private static List<PathNode> BuildPath(
        IReadOnlyList<BendProcessStep> steps,
        double[] angles,
        double[] radii,
        double[] arcLengths,
        double[] segmentLengths)
    {
        var nodes = new List<PathNode>();
        var position = Vector3.Zero;
        var direction = Vector3.UnitX;
        var bendAxis = Vector3.UnitZ;
        var distance = 0.0;

        nodes.Add(new PathNode(position, 0, "Start Point", distance));

        for (var i = 0; i < steps.Count; i++)
        {
            var straight = segmentLengths[i];
            if (straight > 0)
            {
                position += direction * (float)straight;
                distance += straight;
                nodes.Add(new PathNode(position, i + 1, $"Step {i + 1}", distance));
            }

            var angleDeg = angles[i];
            var radius = radii[i];
            if (Math.Abs(angleDeg) <= 0.01 || radius <= 0)
            {
                continue;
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
                nodes.Add(new PathNode(arcPoint, i + 1, $"Bend Arc {i + 1}", arcDistance));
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

    private static void AnchorBendStart(List<PathNode> nodes, double anchorX, double firstBendStartX)
    {
        if (nodes.Count == 0)
        {
            return;
        }

        var offsetX = (float)(anchorX - firstBendStartX);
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

    private static double ResolveBendRadius(BendRecipe recipe, BendProcessStep step)
    {
        if (step.ToolRadius > 0)
        {
            return step.ToolRadius;
        }

        return Math.Max(recipe.TubeDiameter * 1.5, 1);
    }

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

    private sealed record PathNode(Vector3 Position, int StepIndex, string Label, double Distance);
}
