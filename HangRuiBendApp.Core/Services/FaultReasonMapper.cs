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
            "1" => "X轴卡住",
            "2" => "设备碰撞",
            "3" => "液压压力不足",
            "4" => "滑块超程",
            "5" => "后挡料超程",
            "6" => "伺服故障",
            "" or null => "设备异常，未获取故障代码。",
            _ => $"未知故障（代码：{code}）"
        };
    }
}
