using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 机床服务：提供机床运行状态并设置弯曲目标角度。
/// </summary>
public interface IMachineService
{
    /// <summary>
    /// 获取当前机床状态。
    /// </summary>
    /// <returns>机床状态快照。</returns>
    MachineStatus GetStatus();

    /// <summary>
    /// 设置目标弯曲角度。
    /// </summary>
    /// <param name="angle">目标角度（度）。</param>
    void SetTargetAngle(double angle);
}
