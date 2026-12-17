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

    /// <summary>日志点/关键工艺点位目录（当前界面直接使用的一组点位）。</summary>
    IReadOnlyList<TagDescriptor> Tags { get; }

    /// <summary>全量点位资产库（1309 点）；未加载资产库时等于 Tags。</summary>
    IReadOnlyList<TagDescriptor> AllTags { get; }

    /// <summary>当前已订阅的分组名称集合。</summary>
    IReadOnlyCollection<string> SubscribedGroups { get; }

    /// <summary>连接状态变化时触发的事件。</summary>
    event EventHandler<PlcConnectionStateChangedEventArgs>? ConnectionChanged;

    /// <summary>一轮采集完成后触发的事件，参数为本次读到的全部点位。</summary>
    event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsUpdated;

    /// <summary>点位值发生变化时触发的事件，参数为发生变化的点位。</summary>
    event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsChanged;

    /// <summary>订阅一个或多个分组；订阅后周期采集只读取这些分组的点位。</summary>
    /// <param name="groups">分组名称集合。</param>
    void SubscribeGroups(IEnumerable<string> groups);

    /// <summary>取消订阅一个或多个分组。</summary>
    /// <param name="groups">分组名称集合。</param>
    void UnsubscribeGroups(IEnumerable<string> groups);

    /// <summary>清空分组订阅，恢复读取 Tags（兼容旧行为）。</summary>
    void ClearSubscriptions();

    /// <summary>按分组读取点位。</summary>
    /// <param name="group">分组名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>该分组的点位读取结果。</returns>
    Task<IReadOnlyList<PlcTagReadResult>> ReadGroupAsync(
        string group,
        CancellationToken cancellationToken = default);

    /// <summary>按多个分组一次性读取点位。</summary>
    /// <param name="groups">分组名称集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>这些分组的点位读取结果。</returns>
    Task<IReadOnlyList<PlcTagReadResult>> ReadGroupsAsync(
        IEnumerable<string> groups,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 异步连接 PLC。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步连接过程的任务。</returns>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>应用新的连接参数；若原先已连接则会自动重连。</summary>
    /// <param name="settings">新的连接参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示应用过程的任务。</returns>
    Task ApplyConnectionSettingsAsync(PlcConnectionSettings settings, CancellationToken cancellationToken = default);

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
