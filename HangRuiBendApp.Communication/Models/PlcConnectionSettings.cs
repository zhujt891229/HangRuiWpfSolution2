namespace HangRuiBendApp.Communication.Models;

public sealed class PlcConnectionSettings
{
    public string Ip { get; set; } = "192.168.0.1";

    public string CpuType { get; set; } = "S71500";

    public short Rack { get; set; } = 0;

    public short Slot { get; set; } = 1;

    public int Port { get; set; } = 102;

    public int PollIntervalMs { get; set; } = 200;

    public int ReadTimeoutMs { get; set; } = 2000;

    public int WriteTimeoutMs { get; set; } = 2000;

    public bool AutoReconnect { get; set; } = true;

    public int ReconnectBaseDelayMs { get; set; } = 1000;

    public int ReconnectMaxDelayMs { get; set; } = 30000;
}
