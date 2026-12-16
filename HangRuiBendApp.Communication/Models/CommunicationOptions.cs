namespace HangRuiBendApp.Communication.Models;

/// <summary>
/// 通信配置：包含 PLC 连接参数与点位目录两部分。
/// </summary>
public sealed class CommunicationOptions
{
    /// <summary>PLC 连接参数（IP、CPU 类型、机架槽位等）。</summary>
    public PlcConnectionSettings Connection { get; set; } = new();

    /// <summary>需要采集或下发的 PLC 点位目录。</summary>
    public List<TagDescriptor> Tags { get; set; } = new();
}
