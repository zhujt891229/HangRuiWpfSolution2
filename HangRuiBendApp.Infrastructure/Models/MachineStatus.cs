namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 机床运行状态：汇总滑块位置、目标角度与压力等关键数据。
/// </summary>
public sealed class MachineStatus
{
    /// <summary>状态文字描述，例如“待机”“运行中”。</summary>
    public string State { get; init; } = "Standby";

    /// <summary>滑块（RAM 轴）当前位置。</summary>
    public double RamPosition { get; init; }

    /// <summary>目标弯曲角度（度）。</summary>
    public double TargetAngle { get; init; }

    /// <summary>系统压力。</summary>
    public double Pressure { get; init; }

    /// <summary>状态更新时间。</summary>
    public DateTime UpdatedAt { get; init; } = DateTime.Now;

    /// <summary>状态提示文字。</summary>
    public string Message { get; init; } = string.Empty;
}
