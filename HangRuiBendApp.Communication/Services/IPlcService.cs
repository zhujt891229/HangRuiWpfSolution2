using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

/// <summary>
/// PLC 通信服务：负责连接管理、点位读写与周期采集。
/// </summary>
public interface IPlcService : IDisposable
{
    /// <summary>当前是否已连接到 PLC。</summary>
    bool IsConnected { get; }

    /// <summary>是否为用户手动断开（手动断开时不再自动重连）。</summary>
    bool IsManuallyDisconnected { get; }

    /// <summary>当前使用的 PLC 连接参数。</summary>
    PlcConnectionSettings Settings { get; }

    /// <summary>已配置的点位目录。</summary>
    IReadOnlyList<TagDescriptor> Tags { get; }

    /// <summary>连接状态变化时触发的事件。</summary>
    event EventHandler<PlcConnectionStateChangedEventArgs>? ConnectionChanged;

    /// <summary>一轮采集完成后触发的事件，参数为本次读到的全部点位。</summary>
    event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsUpdated;

    /// <summary>
    /// 异步连接 PLC。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步连接过程的任务。</returns>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>手动断开连接，并停止周期采集。</summary>
    void Disconnect();

    /// <summary>
    /// 读取单个点位。
    /// </summary>
    /// <typeparam name="T">期望的返回类型。</typeparam>
    /// <param name="tag">点位描述。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>读取到的工程值；读取失败或类型不匹配时返回 null。</returns>
    Task<T?> ReadAsync<T>(TagDescriptor tag, CancellationToken cancellationToken = default);

    /// <summary>
    /// 向单个点位写入数值。
    /// </summary>
    /// <typeparam name="T">待写入值的类型。</typeparam>
    /// <param name="tag">点位描述。</param>
    /// <param name="value">待写入的工程值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步写入过程的任务。</returns>
    Task WriteAsync<T>(TagDescriptor tag, T value, CancellationToken cancellationToken = default);

    /// <summary>
    /// 批量读取多个点位，尽量减少网络往返。
    /// </summary>
    /// <param name="tags">待读取的点位集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次读取到的点位结果集合。</returns>
    Task<IReadOnlyList<PlcTagReadResult>> ReadBatchAsync(
        IEnumerable<TagDescriptor> tags,
        CancellationToken cancellationToken = default);

    /// <summary>启动周期采集任务。</summary>
    void StartPolling();

    /// <summary>停止周期采集任务。</summary>
    void StopPolling();
}
