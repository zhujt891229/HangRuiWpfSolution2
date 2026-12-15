namespace HangRuiBendApp.Core.Services;

public static class FaultReasonMapper
{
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
