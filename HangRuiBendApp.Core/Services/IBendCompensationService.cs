using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 推弯补偿计算服务：根据实测 D1、D2、测量间距 L 与弯曲半径 R 计算额外推折长度。
/// </summary>
public interface IBendCompensationService
{
    /// <summary>
    /// 计算推弯补偿值。
    /// </summary>
    /// <param name="request">补偿计算输入。</param>
    /// <returns>角度补偿与额外推折长度。</returns>
    BendCompensationResult Calculate(BendCompensationRequest request);
}
