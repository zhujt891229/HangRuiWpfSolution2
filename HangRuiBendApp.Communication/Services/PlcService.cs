using System.Collections.Generic;
using HangRuiBendApp.Communication.Models;
using S7.Net;
using S7.Net.Types;

namespace HangRuiBendApp.Communication.Services;

public sealed class PlcService : IPlcService
{
    private readonly ITagCatalogService _tagCatalog;
    private readonly SemaphoreSlim _sync = new(1, 1);
    private Plc _plc;
    private CancellationTokenSource? _pollingCts;
    private bool _disposed;
    private bool _manualDisconnect = true;
    private int _reconnectDelayMs;

    public PlcService(ITagCatalogService tagCatalog)
    {
        _tagCatalog = tagCatalog;
        Settings = tagCatalog.Options.Connection;
        _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
        _plc = CreatePlc();
    }

    public bool IsConnected => _plc.IsConnected;

    public bool IsManuallyDisconnected => _manualDisconnect;

    public PlcConnectionSettings Settings { get; }

    public IReadOnlyList<TagDescriptor> Tags => _tagCatalog.Tags;

    public event EventHandler<PlcConnectionStateChangedEventArgs>? ConnectionChanged;

    public event EventHandler<IReadOnlyList<PlcTagReadResult>>? TagsUpdated;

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
            RaiseConnectionChanged(true, $"已连接 PLC：{Settings.Ip}");
        }
        catch (Exception ex)
        {
            RaiseConnectionChanged(false, $"PLC 连接失败：{ex.Message}");
            throw;
        }
        finally
        {
            _sync.Release();
        }
    }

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

            RaiseConnectionChanged(false, "PLC 已断开连接。");
        }
        finally
        {
            _sync.Release();
        }
    }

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

        var dataItems = tagList.Select(tag =>
        {
            var item = DataItem.FromAddress(tag.Address);
            item.Count = 1;
            return item;
        }).ToList();

        await _sync.WaitAsync(cancellationToken);

        try
        {
            var result = await _plc.ReadMultipleVarsAsync(dataItems, cancellationToken);
            var timestamp = System.DateTime.Now;
            var readings = new List<PlcTagReadResult>(tagList.Count);

            for (var i = 0; i < tagList.Count && i < result.Count; i++)
            {
                var tag = tagList[i];
                var raw = result[i].Value;
                readings.Add(new PlcTagReadResult(
                    tag.Name,
                    raw,
                    ToEngineeringValue(tag, raw),
                    tag.Unit,
                    timestamp));
            }

            return readings;
        }
        finally
        {
            _sync.Release();
        }
    }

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

                var readings = await ReadBatchAsync(Tags, cancellationToken);
                TagsUpdated?.Invoke(this, readings);
                _reconnectDelayMs = Math.Max(500, Settings.ReconnectBaseDelayMs);
                await Task.Delay(Math.Max(50, Settings.PollIntervalMs), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                RaiseConnectionChanged(false, $"PLC 采集异常：{ex.Message}");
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
            RaiseConnectionChanged(true, $"PLC 已自动重连：{Settings.Ip}");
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
                $"PLC 断线，{delay / 1000.0:F1} 秒后重连：{failure.Message}");
            await Task.Delay(delay, cancellationToken);
        }
    }

    private void EnsureConnected()
    {
        if (!_plc.IsConnected)
        {
            throw new InvalidOperationException("PLC 尚未连接，请先调用 ConnectAsync。");
        }
    }

    private void RaiseConnectionChanged(bool isConnected, string message)
    {
        ConnectionChanged?.Invoke(this, new PlcConnectionStateChangedEventArgs(isConnected, message));
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PlcService));
        }
    }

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
