namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 推弯补偿计算结果：角度补偿与额外推折长度。
/// </summary>
public sealed class BendCompensationResult
{
    /// <summary>计算是否成功。</summary>
    public bool IsSuccess { get; init; }

    /// <summary>失败原因；成功时为空。</summary>
    public string ErrorMessage { get; init; } = string.Empty;

    /// <summary>角度补偿（弧度），即两臂总夹角偏差。</summary>
    public double AngleCompensationRadians { get; init; }

    /// <summary>角度补偿（度）。</summary>
    public double AngleCompensationDegrees { get; init; }

    /// <summary>额外推折长度（mm），即推弯行程补偿值。</summary>
    public double ExtraPushLength { get; init; }

    /// <summary>
    /// 创建成功结果。
    /// </summary>
    /// <param name="angleRadians">角度补偿（弧度）。</param>
    /// <param name="bendRadius">弯曲半径（mm）。</param>
    /// <returns>计算结果。</returns>
    public static BendCompensationResult Success(double angleRadians, double bendRadius)
    {
        return new BendCompensationResult
        {
            IsSuccess = true,
            AngleCompensationRadians = angleRadians,
            AngleCompensationDegrees = angleRadians * 180.0 / Math.PI,
            ExtraPushLength = bendRadius * angleRadians
        };
    }

    /// <summary>
    /// 创建失败结果。
    /// </summary>
    /// <param name="errorMessage">失败原因。</param>
    /// <returns>计算结果。</returns>
    public static BendCompensationResult Failure(string errorMessage)
    {
        return new BendCompensationResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
    }
}
