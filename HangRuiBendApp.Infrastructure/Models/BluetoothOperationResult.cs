namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 蓝牙操作结果。
/// </summary>
public sealed class BluetoothOperationResult
{
    /// <summary>操作是否成功。</summary>
    public bool Success { get; init; }

    /// <summary>结果提示。</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>创建成功结果。</summary>
    public static BluetoothOperationResult Ok(string message) =>
        new() { Success = true, Message = message };

    /// <summary>创建失败结果。</summary>
    public static BluetoothOperationResult Fail(string message) =>
        new() { Success = false, Message = message };
}
