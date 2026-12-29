using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 蓝牙服务 Mock 实现：当前不调用真实蓝牙 API，仅提供接口占位。
/// 待设备型号、协议和 SDK 确认后替换为真实实现。
/// </summary>
public sealed class MockBluetoothDeviceService :
    IBluetoothDeviceScanner,
    IBluetoothConnector,
    IBluetoothPairingService
{
    /// <inheritdoc />
    public Task<IReadOnlyList<BluetoothDeviceInfo>> ScanAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<BluetoothDeviceInfo>>(Array.Empty<BluetoothDeviceInfo>());
    }

    /// <inheritdoc />
    public Task<BluetoothOperationResult> ConnectAsync(
        BluetoothDeviceInfo device,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(BluetoothOperationResult.Fail(
            "Connect: Bluetooth device model is not confirmed; this function is not implemented yet."));
    }

    /// <inheritdoc />
    public Task<BluetoothOperationResult> DisconnectAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(BluetoothOperationResult.Fail(
            "Disconnect: Bluetooth device model is not confirmed; this function is not implemented yet."));
    }

    /// <inheritdoc />
    public Task<BluetoothOperationResult> PairAsync(
        BluetoothDeviceInfo device,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(BluetoothOperationResult.Fail(
            "Pair Device: Bluetooth device model is not confirmed; this function is not implemented yet."));
    }
}
