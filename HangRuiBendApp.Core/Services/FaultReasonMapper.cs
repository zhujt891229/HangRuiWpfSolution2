namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 故障代码映射器：把 PLC 上报的故障代码翻译为中文故障原因。
/// </summary>
public static class FaultReasonMapper
{
    /// <summary>
    /// 将故障代码映射为可读的故障原因文本。
    /// </summary>
    /// <param name="code">PLC 上报的故障代码，可为空。</param>
    /// <returns>对应的中文故障原因描述。</returns>
    public static string Map(string? code)
    {
        return code switch
        {
            "1" => "X-axis Jammed",
            "2" => "Equipment Collision",
            "3" => "Insufficient Hydraulic Pressure",
            "4" => "Ram Over-travel",
            "5" => "Backgauge Over-travel",
            "6" => "Servo Fault",
            "" or null => "Machine abnormality, fault code unavailable.",
            _ => $"Unknown fault (code: {code})"
        };
    }
}
