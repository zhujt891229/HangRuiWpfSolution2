using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

public interface IPlcService : IDisposable
{
    bool IsConnected { get; }

    bool IsManuallyDisconnected { get; }

    PlcConnectionSettings Settings { get; }

    IReadOnlyList<TagDescriptor> Tags { get; }

    event EventHandler<PlcConnectionStateChangedEventArgs>? ConnectionChanged;

    event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsUpdated;

    Task ConnectAsync(CancellationToken cancellationToken = default);

    void Disconnect();

    Task<T?> ReadAsync<T>(TagDescriptor tag, CancellationToken cancellationToken = default);

    Task WriteAsync<T>(TagDescriptor tag, T value, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlcTagReadResult>> ReadBatchAsync(
        IEnumerable<TagDescriptor> tags,
        CancellationToken cancellationToken = default);

    void StartPolling();

    void StopPolling();
}
