namespace HangRuiBendApp.Communication.Models;

/// <summary>
/// PLC 连接参数：描述 PLC 的网络地址、CPU 类型、机架槽位以及通信超时与重连策略。
/// </summary>
public sealed class PlcConnectionSettings
{
    /// <summary>PLC 的 IP 地址。</summary>
    public string Ip { get; set; } = "192.168.0.1";

    /// <summary>PLC 的 CPU 型号名称，例如 S71500、S71200。</summary>
    public string CpuType { get; set; } = "S71500";

    /// <summary>机架号（Rack）。</summary>
    public short Rack { get; set; } = 0;

    /// <summary>槽位号（Slot）。</summary>
    public short Slot { get; set; } = 1;

    /// <summary>通信端口号，ISO-TCP 通常为 102。</summary>
    public int Port { get; set; } = 102;

    /// <summary>轮询采集周期（毫秒）。</summary>
    public int PollIntervalMs { get; set; } = 200;

    /// <summary>读取超时时间（毫秒）。</summary>
    public int ReadTimeoutMs { get; set; } = 2000;

    /// <summary>写入超时时间（毫秒）。</summary>
    public int WriteTimeoutMs { get; set; } = 2000;

    /// <summary>断线后是否自动重连。</summary>
    public bool AutoReconnect { get; set; } = true;

    /// <summary>自动重连的初始退避延时（毫秒）。</summary>
    public int ReconnectBaseDelayMs { get; set; } = 1000;

    /// <summary>自动重连的最大退避延时（毫秒）。</summary>
    public int ReconnectMaxDelayMs { get; set; } = 30000;

    /// <summary>原始 WinCC 连接名称，仅用于追溯。</summary>
    public string SourceConnectionName { get; set; } = string.Empty;

    /// <summary>连接参数备注。</summary>
    public string Remark { get; set; } = string.Empty;
}
