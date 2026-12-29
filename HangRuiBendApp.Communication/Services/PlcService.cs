using System.Collections.Generic;
using HangRuiBendApp.Communication.Models;
using S7.Net;
using S7.Net.Types;

namespace HangRuiBendApp.Communication.Services;

/// <summary>
/// 基于 S7.Net 的 PLC 通信服务实现：负责连接管理、点位读写、周期采集与断线自动重连。
/// 所有 PLC 操作通过信号量串行化，避免并发访问同一连接。
/// </summary>
public sealed class PlcService : IPlcService
{
    /// <summary>点位目录服务，提供连接参数与关键工艺点位清单。</summary>
    private readonly ITagCatalogService _tagCatalog;

    /// <summary>全量点位资产库服务（可选），提供 1309 点及分组。</summary>
    private readonly ITagLibraryService? _tagLibrary;

    /// <summary>已订阅分组集合。</summary>
    private readonly HashSet<string> _subscribedGroups = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>上一次采集到的原始值，用于变化检测。</summary>
    private readonly Dictionary<string, object?> _lastValues = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>串行化 PLC 访问的信号量。</summary>
    private readonly SemaphoreSlim _sync = new(1, 1);

    /// <summary>底层 S7 通信对象。</summary>
    private Plc _plc;

    /// <summary>周期采集任务的取消源。</summary>
    private CancellationTokenSource? _pollingCts;

    /// <summary>服务是否已释放。</summary>
    private bool _disposed;

    /// <summary>是否为用户手动断开；手动断开时不再自动重连。</summary>
    private bool _manualDisconnect = true;

    /// <summary>当前自动重连的退避延时（毫秒）。</summary>
    private int _reconnectDelayMs;

    /// <summary>
    /// 创建 PLC 服务并建立通信对象。
    /// </summary>
    /// <param name="tagCatalog">关键工艺点位目录服务。</param>
    /// <param name="tagLibrary">全量点位资产库服务，可为空。</param>
    public PlcService(ITagCatalogService tagCatalog, ITagLibraryService? tagLibrary = null)
    {
        _tagCatalog = tagCatalog;
        _tagLibrary = tagLibrary;
        Settings = tagCatalog.Options.Connection;
        if (_tagLibrary?.Connection is not null)
        {
            Settings = _tagLibrary.Connection;
        }

        _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
        _plc = CreatePlc();
    }

    /// <summary>当前是否已连接到 PLC。</summary>
    public bool IsConnected => _plc.IsConnected;

    /// <summary>是否为用户手动断开。</summary>
    public bool IsManuallyDisconnected => _manualDisconnect;

    /// <summary>当前使用的 PLC 连接参数。</summary>
    public PlcConnectionSettings Settings { get; }

    /// <summary>关键工艺点位目录（兼容现有页面）。</summary>
    public IReadOnlyList<TagDescriptor> Tags => _tagCatalog.Tags;

    /// <summary>全量点位资产库；资产库未加载时返回关键工艺点位目录。</summary>
    public IReadOnlyList<TagDescriptor> AllTags => _tagLibrary?.Tags ?? _tagCatalog.Tags;

    /// <summary>当前订阅的分组。</summary>
    public IReadOnlyCollection<string> SubscribedGroups => _subscribedGroups;

    /// <summary>连接状态变化时触发的事件。</summary>
    public event EventHandler<PlcConnectionStateChangedEventArgs>? ConnectionChanged;

    /// <summary>一轮采集完成后触发的事件。</summary>
    public event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsUpdated;

    /// <summary>点位发生变化时触发的事件。</summary>
    public event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsChanged;

    /// <summary>
    /// 异步连接 PLC；已连接时直接返回。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步连接过程的任务。</returns>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        await _sync.WaitAsync(cancellationToken);

        try
        {
            if (_plc.IsConnected)
            {
                return;
            }

            await _plc.OpenAsync(cancellationToken);
            _manualDisconnect = false;
            RaiseConnectionChanged(true, $"PLC connected: {Settings.Ip}");
        }
        catch (Exception ex)
        {
            RaiseConnectionChanged(false, $"PLC connection failed: {ex.Message}");
            throw;
        }
        finally
        {
            _sync.Release();
        }
    }

    /// <summary>应用新的连接参数；若原先已连接则会自动重连。</summary>
    /// <param name="settings">新的连接参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示应用过程的任务。</returns>
    public async Task ApplyConnectionSettingsAsync(
        PlcConnectionSettings settings,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        await _sync.WaitAsync(cancellationToken);

        bool wasConnected;
        bool wasPolling;
        try
        {
            wasConnected = _plc.IsConnected;
            wasPolling = _pollingCts is not null;
            StopPolling();
            if (_plc.IsConnected)
            {
                _plc.Close();
            }

            Settings.Ip = settings.Ip;
            Settings.CpuType = settings.CpuType;
            Settings.Rack = settings.Rack;
            Settings.Slot = settings.Slot;
            Settings.Port = settings.Port;
            Settings.PollIntervalMs = settings.PollIntervalMs;
            Settings.ReadTimeoutMs = settings.ReadTimeoutMs;
            Settings.WriteTimeoutMs = settings.WriteTimeoutMs;
            Settings.AutoReconnect = settings.AutoReconnect;
            Settings.ReconnectBaseDelayMs = settings.ReconnectBaseDelayMs;
            Settings.ReconnectMaxDelayMs = settings.ReconnectMaxDelayMs;
            Settings.SourceConnectionName = settings.SourceConnectionName;
            Settings.Remark = settings.Remark;

            _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
            _manualDisconnect = true;
            _lastValues.Clear();
            _plc = CreatePlc();
            RaiseConnectionChanged(false, $"Connection parameters updated: {Settings.Ip}:{Settings.Port}; reconnecting.");
        }
        finally
        {
            _sync.Release();
        }

        if (!wasConnected && !wasPolling)
        {
            return;
        }

        try
        {
            await ConnectAsync(cancellationToken);
            StartPolling();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // ConnectAsync 已触发连接失败事件，这里保留错误状态供界面显示。
        }
    }

    /// <summary>手动断开连接，并停止周期采集。</summary>
    public void Disconnect()
    {
        ThrowIfDisposed();
        _sync.Wait();

        try
        {
            _manualDisconnect = true;
            StopPolling();
            if (_plc.IsConnected)
            {
                _plc.Close();
            }

            RaiseConnectionChanged(false, "PLC disconnected.");
        }
        finally
        {
            _sync.Release();
        }
    }

    /// <summary>
    /// 读取单个点位并返回换算后的工程值。
    /// </summary>
    /// <typeparam name="T">期望的返回类型。</typeparam>
    /// <param name="tag">点位描述。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>读取到的工程值；无法换算或转换失败时返回 null。</returns>
    public async Task<T?> ReadAsync<T>(TagDescriptor tag, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        await _sync.WaitAsync(cancellationToken);

        try
        {
            var raw = await _plc.ReadAsync(tag.Address, cancellationToken);
            var engineering = ToEngineeringValue(tag, raw);

            if (engineering.HasValue)
            {
                return ConvertValue<T>(engineering.Value);
            }

            if (raw is T typed)
            {
                return typed;
            }

            return (T)Convert.ChangeType(raw ?? string.Empty, typeof(T));
        }
        finally
        {
            _sync.Release();
        }
    }

    /// <summary>
    /// 向单个点位写入数值（写入前按点位的比例与偏移做反向换算）。
    /// </summary>
    /// <typeparam name="T">待写入值的类型。</typeparam>
    /// <param name="tag">点位描述。</param>
    /// <param name="value">待写入的工程值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步写入过程的任务。</returns>
    public async Task WriteAsync<T>(TagDescriptor tag, T value, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        var plcValue = ToPlcValue(tag, value);
        await _sync.WaitAsync(cancellationToken);

        try
        {
            await _plc.WriteAsync(tag.Address, plcValue, cancellationToken);
        }
        finally
        {
            _sync.Release();
        }
    }

    /// <summary>单次读请求的字节预算，低于 S7 协议 PDU 上限（960），留有余量。</summary>
    private const int MaxReadRequestBytes = 900;

    /// <summary>每个点位在 S7 多变量读请求中的协议开销估算（约 52 字节/点）。</summary>
    private const int EstimatedItemOverheadBytes = 48;

    /// <summary>
    /// 批量读取多个点位：按 S7 PDU 上限自动分块，避免单次请求超限；
    /// 仍尽量减少网络往返，并在同一信号量内串行化。
    /// </summary>
    /// <param name="tags">待读取的点位集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次读取到的点位结果集合。</returns>
    public async Task<IReadOnlyList<PlcTagReadResult>> ReadBatchAsync(
        IEnumerable<TagDescriptor> tags,
        CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        var tagList = tags.ToList();
        if (tagList.Count == 0)
        {
            return Array.Empty<PlcTagReadResult>();
        }

        var timestamp = System.DateTime.Now;
        var chunks = SplitByRequestSize(tagList);
        var readings = new List<PlcTagReadResult>(tagList.Count);

        await _sync.WaitAsync(cancellationToken);

        try
        {
            foreach (var chunk in chunks)
            {
                var chunkReadings = await ReadChunkAsync(chunk, timestamp, cancellationToken);
                readings.AddRange(chunkReadings);
            }

            return readings;
        }
        finally
        {
            _sync.Release();
        }
    }

    /// <summary>按估算的请求大小把点位拆分为多个块，每块不超过 PDU 预算。</summary>
    private static List<List<TagDescriptor>> SplitByRequestSize(List<TagDescriptor> tags)
    {
        var chunks = new List<List<TagDescriptor>>();
        var current = new List<TagDescriptor>();
        var bytes = 0;

        foreach (var tag in tags)
        {
            var size = EstimatedItemOverheadBytes + EstimateDataBytes(tag.DataType);
            if (current.Count > 0 && bytes + size > MaxReadRequestBytes)
            {
                chunks.Add(current);
                current = new List<TagDescriptor>();
                bytes = 0;
            }

            current.Add(tag);
            bytes += size;
        }

        if (current.Count > 0)
        {
            chunks.Add(current);
        }

        return chunks;
    }

    /// <summary>估算单个点位的数据字节数。</summary>
    private static int EstimateDataBytes(TagDataType dataType) => dataType switch
    {
        TagDataType.Bit => 1,
        TagDataType.Byte => 1,
        TagDataType.Word or TagDataType.Int => 2,
        TagDataType.DWord or TagDataType.DInt or TagDataType.Real => 4,
        TagDataType.LReal => 8,
        _ => 4
    };

    /// <summary>读取一个分块；若仍触发 PDU 超限则自动拆半递归重试，适配更低的 PDU 上限。</summary>
    private async Task<List<PlcTagReadResult>> ReadChunkAsync(
        List<TagDescriptor> chunk,
        System.DateTime timestamp,
        CancellationToken cancellationToken)
    {
        var dataItems = chunk.Select(CreateDataItem).ToList();
        try
        {
            var result = await _plc.ReadMultipleVarsAsync(dataItems, cancellationToken);
            return BuildReadings(chunk, result, timestamp);
        }
        catch (Exception ex) when (chunk.Count > 1 && IsPduLimitError(ex))
        {
            var mid = chunk.Count / 2;
            var left = await ReadChunkAsync(chunk.GetRange(0, mid), timestamp, cancellationToken);
            var right = await ReadChunkAsync(chunk.GetRange(mid, chunk.Count - mid), timestamp, cancellationToken);
            left.AddRange(right);
            return left;
        }
    }

    /// <summary>判断异常是否为 S7 PDU 请求超限。</summary>
    private static bool IsPduLimitError(Exception ex)
    {
        var message = ex.Message;
        return message.Contains("Too many vars", StringComparison.OrdinalIgnoreCase)
               || message.Contains("protocol limit", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 按点位配置构造 S7 DataItem：DataItem.FromAddress 对 DBD 默认按 DWord 解析，
    /// 浮点点位需按配置修正 VarType，否则 Real/LReal 读数会错。
    /// </summary>
    private static DataItem CreateDataItem(TagDescriptor tag)
    {
        var item = DataItem.FromAddress(tag.Address);
        item.Count = 1;
        if (tag.DataType == TagDataType.LReal)
        {
            item.VarType = VarType.LReal;
        }
        else if (tag.DataType == TagDataType.Real)
        {
            item.VarType = VarType.Real;
        }

        return item;
    }

    /// <summary>把一批 DataItem 结果转换为点位读数。</summary>
    private static List<PlcTagReadResult> BuildReadings(
        List<TagDescriptor> chunk,
        IReadOnlyList<DataItem> result,
        System.DateTime timestamp)
    {
        var readings = new List<PlcTagReadResult>(chunk.Count);
        for (var i = 0; i < chunk.Count && i < result.Count; i++)
        {
            var tag = chunk[i];
            var raw = result[i].Value;
            readings.Add(new PlcTagReadResult(
                tag.Name,
                raw,
                ToEngineeringValue(tag, raw),
                tag.Unit,
                timestamp,
                tag.Group,
                true));
        }

        return readings;
    }

    /// <summary>订阅一个或多个点位分组。</summary>
    /// <param name="groups">分组名称集合。</param>
    public void SubscribeGroups(IEnumerable<string> groups)
    {
        foreach (var group in groups.Where(g => !string.IsNullOrWhiteSpace(g)))
        {
            _subscribedGroups.Add(group);
        }
    }

    /// <summary>取消订阅一个或多个点位分组。</summary>
    /// <param name="groups">分组名称集合。</param>
    public void UnsubscribeGroups(IEnumerable<string> groups)
    {
        foreach (var group in groups)
        {
            _subscribedGroups.Remove(group);
        }
    }

    /// <summary>清空分组订阅，恢复读取关键工艺点位。</summary>
    public void ClearSubscriptions()
    {
        _subscribedGroups.Clear();
    }

    /// <summary>按分组读取点位。</summary>
    /// <param name="group">分组名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>该分组的点位读取结果。</returns>
    public Task<IReadOnlyList<PlcTagReadResult>> ReadGroupAsync(
        string group,
        CancellationToken cancellationToken = default)
    {
        var tags = AllTags.Where(tag =>
            string.Equals(tag.Group, group, StringComparison.OrdinalIgnoreCase)
            && tag.IsPollingEnabled).ToList();
        return ReadBatchAsync(tags, cancellationToken);
    }

    /// <summary>按多个分组一次性读取点位。</summary>
    /// <param name="groups">分组名称集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>这些分组的点位读取结果。</returns>
    public Task<IReadOnlyList<PlcTagReadResult>> ReadGroupsAsync(
        IEnumerable<string> groups,
        CancellationToken cancellationToken = default)
    {
        var groupSet = new HashSet<string>(groups.Where(g => !string.IsNullOrWhiteSpace(g)), StringComparer.OrdinalIgnoreCase);
        var tags = AllTags.Where(tag =>
            tag.IsPollingEnabled && groupSet.Contains(tag.Group)).ToList();
        return ReadBatchAsync(tags, cancellationToken);
    }

    /// <summary>
    /// 获取本轮周期采集应读取的点位：
    /// 有分组订阅时读取订阅组的点位；否则读取关键工艺点位（兼容旧行为）。
    /// </summary>
    /// <returns>待读取点位列表。</returns>
    private List<TagDescriptor> GetActiveTags()
    {
        if (_subscribedGroups.Count == 0)
        {
            return Tags.Where(tag => tag.IsPollingEnabled).ToList();
        }

        return AllTags
            .Where(tag => tag.IsPollingEnabled && _subscribedGroups.Contains(tag.Group))
            .ToList();
    }

    /// <summary>启动周期采集任务（重复调用不会重复启动）。</summary>
    public void StartPolling()
    {
        ThrowIfDisposed();
        if (_pollingCts is not null)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        _pollingCts = cts;
        _ = Task.Run(() => PollLoopAsync(cts.Token), CancellationToken.None);
    }

    /// <summary>停止周期采集任务。</summary>
    public void StopPolling()
    {
        var cts = _pollingCts;
        if (cts is null)
        {
            return;
        }

        _pollingCts = null;
        cts.Cancel();
        cts.Dispose();
    }

    /// <summary>释放资源：停止采集、关闭连接并释放信号量。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopPolling();
        if (_plc.IsConnected)
        {
            _plc.Close();
        }

        _sync.Dispose();
        _disposed = true;
    }

    /// <summary>
    /// 根据连接参数创建 S7 通信对象。
    /// </summary>
    /// <returns>配置好的 PLC 通信对象。</returns>
    private Plc CreatePlc()
    {
        var plc = new Plc(
            ParseCpuType(Settings.CpuType),
            Settings.Ip,
            Settings.Port,
            Settings.Rack,
            Settings.Slot)
        {
            ReadTimeout = Settings.ReadTimeoutMs,
            WriteTimeout = Settings.WriteTimeoutMs
        };

        return plc;
    }

    /// <summary>
    /// 把配置中的 CPU 型号名称解析为 S7.Net 的枚举值，无法识别时默认使用 S71500。
    /// </summary>
    /// <param name="value">CPU 型号名称。</param>
    /// <returns>对应的 CPU 类型枚举值。</returns>
    private static CpuType ParseCpuType(string value)
    {
        return value.ToUpperInvariant() switch
        {
            "S7200" => CpuType.S7200,
            "S7200SMART" => CpuType.S7200Smart,
            "S7300" => CpuType.S7300,
            "S7400" => CpuType.S7400,
            "S71200" => CpuType.S71200,
            _ => CpuType.S71500
        };
    }

    /// <summary>
    /// 周期采集主循环：读取全部点位并触发事件；断线时按退避策略自动重连。
    /// </summary>
    /// <param name="cancellationToken">取消令牌，收到取消请求时退出循环。</param>
    /// <returns>表示采集循环的任务。</returns>
    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (!IsConnected)
                {
                    if (_manualDisconnect || !Settings.AutoReconnect)
                    {
                        await Task.Delay(1000, cancellationToken);
                        continue;
                    }

                    await TryAutoReconnectAsync(cancellationToken);
                    continue;
                }

                var activeTags = GetActiveTags();
                var readings = await ReadBatchAsync(activeTags, cancellationToken);

                var changed = new List<PlcTagReadResult>();
                var allReadings = new List<PlcTagReadResult>(readings.Count);
                foreach (var reading in readings)
                {
                    var isChanged = !_lastValues.TryGetValue(reading.Name, out var previous)
                                    || !Equals(previous, reading.RawValue);
                    var normalized = reading with { IsChanged = isChanged };
                    allReadings.Add(normalized);

                    if (isChanged)
                    {
                        _lastValues[reading.Name] = reading.RawValue;
                        changed.Add(normalized);
                    }
                }

                TagsUpdated?.Invoke(this, allReadings);
                if (changed.Count > 0)
                {
                    TagsChanged?.Invoke(this, changed);
                }

                _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
                await Task.Delay(Math.Max(50, Settings.PollIntervalMs), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                RaiseConnectionChanged(false, $"PLC acquisition error: {ex.Message}");
                if (!_manualDisconnect && Settings.AutoReconnect)
                {
                    await TryAutoReconnectAsync(cancellationToken);
                }
                else
                {
                    await Task.Delay(Math.Max(1000, Settings.PollIntervalMs), cancellationToken);
                }
            }
        }
    }

    /// <summary>
    /// 尝试自动重连：失败时按指数退避延时后再次尝试。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示重连过程的任务。</returns>
    private async Task TryAutoReconnectAsync(CancellationToken cancellationToken)
    {
        Exception? failure = null;
        await _sync.WaitAsync(cancellationToken);

        try
        {
            if (_plc.IsConnected)
            {
                _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
                return;
            }

            await _plc.OpenAsync(cancellationToken);
            _manualDisconnect = false;
            _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
            RaiseConnectionChanged(true, $"PLC auto-reconnected: {Settings.Ip}");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        finally
        {
            _sync.Release();
        }

        if (failure is not null)
        {
            var delay = _reconnectDelayMs;
            _reconnectDelayMs = Math.Min(delay * 2, Math.Max(1000, Settings.ReconnectMaxDelayMs));
            RaiseConnectionChanged(false,
                $"PLC disconnected, reconnecting in {delay / 1000.0:F1} s: {failure.Message}");
            await Task.Delay(delay, cancellationToken);
        }
    }

    /// <summary>确保 PLC 已连接，未连接时抛出异常。</summary>
    private void EnsureConnected()
    {
        if (!_plc.IsConnected)
        {
            throw new InvalidOperationException("PLC is not connected; call ConnectAsync first.");
        }
    }

    /// <summary>
    /// 触发连接状态变化事件。
    /// </summary>
    /// <param name="isConnected">当前是否已连接。</param>
    /// <param name="message">状态说明文字。</param>
    private void RaiseConnectionChanged(bool isConnected, string message)
    {
        ConnectionChanged?.Invoke(this, new PlcConnectionStateChangedEventArgs(isConnected, message));
    }

    /// <summary>服务已释放时抛出 <see cref="ObjectDisposedException"/>。</summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PlcService));
        }
    }

    /// <summary>
    /// 把 PLC 原始值换算为工程值：工程值 = 原始值 × Scale + Offset。
    /// </summary>
    /// <param name="tag">点位描述，提供比例与偏移。</param>
    /// <param name="raw">PLC 原始读数。</param>
    /// <returns>换算后的工程值；原始值不是数值类型时返回 null。</returns>
    private static double? ToEngineeringValue(TagDescriptor tag, object? raw)
    {
        var value = raw switch
        {
            bool b => b ? 1d : 0d,
            byte v => v,
            sbyte v => v,
            short v => v,
            ushort v => v,
            int v => v,
            uint v => v,
            long v => v,
            ulong v => v,
            float v => v,
            double v => v,
            _ => double.NaN
        };

        if (double.IsNaN(value))
        {
            return null;
        }

        return value * tag.Scale + tag.Offset;
    }

    /// <summary>
    /// 把工程值反向换算为 PLC 可写入的原始值，并按点位数据类型转换。
    /// </summary>
    /// <typeparam name="T">待写入值的类型。</typeparam>
    /// <param name="tag">点位描述，提供数据类型、比例与偏移。</param>
    /// <param name="value">待写入的工程值。</param>
    /// <returns>可直接写入 PLC 的原始值。</returns>
    private static object ToPlcValue<T>(TagDescriptor tag, T value)
    {
        if (tag.DataType == TagDataType.Bit)
        {
            return Convert.ToBoolean(value);
        }

        var raw = Convert.ToDouble(value);
        if (tag.Scale != 0)
        {
            raw = (raw - tag.Offset) / tag.Scale;
        }

        return tag.DataType switch
        {
            TagDataType.Byte => Convert.ToByte(raw),
            TagDataType.Word => Convert.ToUInt16(raw),
            TagDataType.Int => Convert.ToInt16(raw),
            TagDataType.DWord => Convert.ToUInt32(raw),
            TagDataType.DInt => Convert.ToInt32(raw),
            TagDataType.Real => Convert.ToSingle(raw),
            TagDataType.LReal => raw,
            _ => raw
        };
    }

    /// <summary>
    /// 把工程值转换为调用方要求的类型。
    /// </summary>
    /// <typeparam name="T">目标类型。</typeparam>
    /// <param name="value">工程值。</param>
    /// <returns>转换后的值。</returns>
    private static T ConvertValue<T>(double value)
    {
        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        object converted = targetType == typeof(double) ? value
            : targetType == typeof(float) ? Convert.ToSingle(value)
            : targetType == typeof(int) ? Convert.ToInt32(value)
            : targetType == typeof(short) ? Convert.ToInt16(value)
            : targetType == typeof(long) ? Convert.ToInt64(value)
            : Convert.ChangeType(value, targetType);

        return (T)converted;
    }
}
