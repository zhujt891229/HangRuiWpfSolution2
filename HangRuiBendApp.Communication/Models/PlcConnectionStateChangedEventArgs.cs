namespace HangRuiBendApp.Communication.Models;

public sealed class PlcConnectionStateChangedEventArgs : EventArgs
{
    public PlcConnectionStateChangedEventArgs(bool isConnected, string message)
    {
        IsConnected = isConnected;
        Message = message;
    }

    public bool IsConnected { get; }

    public string Message { get; }

    public DateTime Timestamp { get; } = DateTime.Now;
}
