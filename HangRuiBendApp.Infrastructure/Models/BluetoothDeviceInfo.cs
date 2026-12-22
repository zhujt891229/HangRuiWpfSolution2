namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 蓝牙设备信息。
/// </summary>
public sealed class BluetoothDeviceInfo
{
    /// <summary>设备名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>设备地址。</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>信号强度。</summary>
    public int Rssi { get; set; }

    /// <summary>是否已配对。</summary>
    public bool IsPaired { get; set; }

    /// <summary>是否已连接。</summary>
    public bool IsConnected { get; set; }

    /// <inheritdoc />
    public override string ToString() => string.IsNullOrWhiteSpace(Address)
        ? Name
        : $"{Name} ({Address})";
}
