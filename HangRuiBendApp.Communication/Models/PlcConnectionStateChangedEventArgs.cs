namespace HangRuiBendApp.Communication.Models;

/// <summary>
/// PLC 连接状态变化事件参数：携带连接结果与提示信息。
/// </summary>
public sealed class PlcConnectionStateChangedEventArgs : EventArgs
{
    /// <summary>
    /// 创建连接状态事件参数。
    /// </summary>
    /// <param name="isConnected">当前是否已连接。</param>
    /// <param name="message">状态说明文字。</param>
    public PlcConnectionStateChangedEventArgs(bool isConnected, string message)
    {
        IsConnected = isConnected;
        Message = message;
    }

    /// <summary>当前是否已连接 PLC。</summary>
    public bool IsConnected { get; }

    /// <summary>状态说明文字，用于界面提示。</summary>
    public string Message { get; }

    /// <summary>状态变化的时间戳。</summary>
    public DateTime Timestamp { get; } = DateTime.Now;
}
