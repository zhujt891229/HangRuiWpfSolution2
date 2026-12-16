namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 报警级别，用于区分告警对生产过程的影响程度。
/// </summary>
public enum AlarmLevel
{
    /// <summary>提示信息：仅记录，不影响设备运行。</summary>
    Info,

    /// <summary>警告：需要注意，但设备仍可继续运行。</summary>
    Warning,

    /// <summary>故障：设备已停止或禁止启动，需要人工处理。</summary>
    Fault
}
