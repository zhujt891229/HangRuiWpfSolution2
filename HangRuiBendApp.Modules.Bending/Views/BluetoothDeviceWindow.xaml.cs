using System.Windows;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;

namespace HangRuiBendApp.Modules.Bending.Views;

/// <summary>
/// 蓝牙设备弹窗：界面依赖扫描、连接、配对接口；当前使用 Mock 实现占位。
/// </summary>
public partial class BluetoothDeviceWindow : Window
{
    private readonly IBluetoothDeviceScanner _scanner;
    private readonly IBluetoothConnector _connector;
    private readonly IBluetoothPairingService _pairingService;

    /// <summary>创建蓝牙设备弹窗，使用默认 Mock 服务。</summary>
    public BluetoothDeviceWindow()
        : this(new MockBluetoothDeviceService(), new MockBluetoothDeviceService(), new MockBluetoothDeviceService())
    {
    }

    /// <summary>创建蓝牙设备弹窗。</summary>
    /// <param name="scanner">扫描服务。</param>
    /// <param name="connector">连接服务。</param>
    /// <param name="pairingService">配对服务。</param>
    public BluetoothDeviceWindow(
        IBluetoothDeviceScanner scanner,
        IBluetoothConnector connector,
        IBluetoothPairingService pairingService)
    {
        _scanner = scanner;
        _connector = connector;
        _pairingService = pairingService;
        InitializeComponent();
    }

    /// <summary>扫描设备。</summary>
    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        var devices = await _scanner.ScanAsync();
        DeviceList.ItemsSource = devices;
        StatusTextBlock.Text = devices.Count == 0
            ? LocalizationManager.Translate("Scan completed: no Bluetooth device found; device model is not confirmed.")
            : LocalizationManager.Translate($"Scan completed: {devices.Count} Bluetooth devices found.");
    }

    /// <summary>建立连接。</summary>
    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedDevice(out var device))
        {
            return;
        }

        var result = await _connector.ConnectAsync(device!);
        ShowResult(result);
    }

    /// <summary>配对处理。</summary>
    private async void Pair_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedDevice(out var device))
        {
            return;
        }

        var result = await _pairingService.PairAsync(device!);
        ShowResult(result);
    }

    /// <summary>关闭弹窗。</summary>
    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private bool TryGetSelectedDevice(out BluetoothDeviceInfo? device)
    {
        device = DeviceList.SelectedItem as BluetoothDeviceInfo;
        if (device is null)
        {
            StatusTextBlock.Text = LocalizationManager.Translate("Scan and select a Bluetooth device first.");
            return false;
        }

        return true;
    }

    private void ShowResult(BluetoothOperationResult result)
    {
        StatusTextBlock.Text = LocalizationManager.Translate(result.Message);
    }
}
