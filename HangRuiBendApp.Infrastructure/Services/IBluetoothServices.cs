using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>蓝牙设备扫描服务。</summary>
public interface IBluetoothDeviceScanner
{
    /// <summary>扫描附近设备。</summary>
    Task<IReadOnlyList<BluetoothDeviceInfo>> ScanAsync(CancellationToken cancellationToken = default);
}

/// <summary>蓝牙连接服务。</summary>
public interface IBluetoothConnector
{
    /// <summary>连接指定设备。</summary>
    Task<BluetoothOperationResult> ConnectAsync(
        BluetoothDeviceInfo device,
        CancellationToken cancellationToken = default);

    /// <summary>断开当前连接。</summary>
    Task<BluetoothOperationResult> DisconnectAsync(CancellationToken cancellationToken = default);
}

/// <summary>蓝牙配对服务。</summary>
public interface IBluetoothPairingService
{
    /// <summary>配对指定设备。</summary>
    Task<BluetoothOperationResult> PairAsync(
        BluetoothDeviceInfo device,
        CancellationToken cancellationToken = default);
}
