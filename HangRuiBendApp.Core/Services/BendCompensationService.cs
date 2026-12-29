using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 推弯补偿计算实现：按 Δθ = atan((D2 - D1) / L)、ΔL = R * Δθ 计算额外推折长度。
/// </summary>
public sealed class BendCompensationService : IBendCompensationService
{
    /// <summary>
    /// 计算推弯补偿值。
    /// </summary>
    /// <param name="request">补偿计算输入。</param>
    /// <returns>角度补偿与额外推折长度。</returns>
    public BendCompensationResult Calculate(BendCompensationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!double.IsFinite(request.D1)
            || !double.IsFinite(request.D2)
            || !double.IsFinite(request.MeasurementSpan)
            || !double.IsFinite(request.BendRadius))
        {
            return BendCompensationResult.Failure("Input data is out of the valid range.");
        }

        if (request.MeasurementSpan <= 0)
        {
            return BendCompensationResult.Failure("Measurement Span L must be greater than 0.");
        }

        if (request.BendRadius <= 0)
        {
            return BendCompensationResult.Failure("Bend Radius R must be greater than 0.");
        }

        if (request.D1 <= 0 || request.D2 <= 0)
        {
            return BendCompensationResult.Failure("D1 and D2 must be greater than 0.");
        }

        // 对应工程师给出的补偿公式：ΔL = R * ArcTan((D2 - D1) / L)，
        // 按竖直高度 L 的几何关系取反正切；小偏差时与反正弦结果一致。
        var ratio = (request.D2 - request.D1) / request.MeasurementSpan;
        var angleRadians = Math.Atan(ratio);
        var result = BendCompensationResult.Success(angleRadians, request.BendRadius);
        if (!double.IsFinite(result.ExtraPushLength))
        {
            return BendCompensationResult.Failure("Input data is out of the valid range.");
        }

        return result;
    }
}
