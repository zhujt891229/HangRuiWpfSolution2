using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 工序状态服务实现：按候选点位推断阶段、记录完成数量与阶段历史。
/// </summary>
/// <remarks>
/// 当前只用于状态显示和节拍记录，不派发任何 PLC 写指令。
/// 候选点位尚未全部现场确认，未找到反馈点位时状态显示为“未知”。
/// </remarks>
public sealed class ProductionFlowService : IProductionFlowService
{
    private readonly object _sync = new();
    private readonly List<ProductionStageRecord> _history = new();

    private ProductionStage _stage = ProductionStage.Unknown;
    private DateTime? _stageEnteredAt;
    private DateTime? _cycleStartedAt;
    private DateTime? _cycleCompletedAt;
    private int _completedCount;
    private int? _lastKnownCount;
    private IReadOnlyList<string> _activeSignals = Array.Empty<string>();
    private string _statusMessage = "No process feedback point found; state is unknown.";
    private bool _hasSignalDefinitions;
    private ProductionCycleSnapshot _current;

    /// <summary>创建工序状态服务并初始化未知状态。</summary>
    public ProductionFlowService()
    {
        _current = BuildSnapshot();
    }

    /// <inheritdoc />
    public ProductionCycleSnapshot Current
    {
        get
        {
            lock (_sync)
            {
                return _current;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler<ProductionCycleSnapshot>? StateChanged;

    /// <inheritdoc />
    public void Reset()
    {
        lock (_sync)
        {
            _stage = ProductionStage.Unknown;
            _stageEnteredAt = null;
            _cycleStartedAt = null;
            _cycleCompletedAt = null;
            _completedCount = 0;
            _lastKnownCount = null;
            _activeSignals = Array.Empty<string>();
            _statusMessage = "No process feedback point found; state is unknown.";
            _hasSignalDefinitions = false;
            _history.Clear();
            PublishSnapshot();
        }
    }

    /// <inheritdoc />
    public void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings)
    {
        ArgumentNullException.ThrowIfNull(readings);

        lock (_sync)
        {
            var now = DateTime.Now;
            var activeSignals = EvaluateActiveSignals(readings);
            var hasSignalDefinitions = HasAnySignalDefinition(readings);
            var emergencyStop = ReadBool(readings, ProductionSignalDefinitions.EmergencyStopCandidates) ?? false;
            var systemFault = ReadBool(readings, ProductionSignalDefinitions.SystemFaultCandidates) ?? false;
            var count = ReadCompletedCount(readings);
            var countIncreased = count.HasValue
                                 && _lastKnownCount.HasValue
                                 && count.Value > _lastKnownCount.Value;

            if (count.HasValue)
            {
                _completedCount = count.Value;
            }

            var nextStage = ResolveStage(
                activeSignals,
                hasSignalDefinitions,
                countIncreased,
                emergencyStop || systemFault);

            UpdateStage(nextStage, now);

            _activeSignals = activeSignals;
            _hasSignalDefinitions = hasSignalDefinitions;
            _statusMessage = BuildStatusMessage(
                nextStage,
                activeSignals,
                hasSignalDefinitions,
                emergencyStop,
                systemFault);
            _lastKnownCount = count ?? _lastKnownCount;

            PublishSnapshot();
        }
    }

    /// <summary>
    /// 根据反馈信号和完成数量推断当前阶段。
    /// </summary>
    private ProductionStage ResolveStage(
        IReadOnlyList<string> activeSignals,
        bool hasSignalDefinitions,
        bool countIncreased,
        bool faultActive)
    {
        if (faultActive)
        {
            return ProductionStage.Fault;
        }

        if (countIncreased && activeSignals.Count == 0)
        {
            return ProductionStage.Completed;
        }

        foreach (var stage in ProductionSignalDefinitions.StagePriority)
        {
            var matched = ProductionSignalDefinitions.Defaults
                .Any(definition => definition.Stage == stage
                                   && activeSignals.Contains(definition.Label, StringComparer.Ordinal));
            if (matched)
            {
                return stage;
            }
        }

        if (!hasSignalDefinitions)
        {
            return ProductionStage.Unknown;
        }

        if (_stage == ProductionStage.Completed)
        {
            return ProductionStage.Completed;
        }

        return ProductionStage.Idle;
    }

    /// <summary>
    /// 更新阶段进入时间、生产节拍和阶段历史。
    /// </summary>
    private void UpdateStage(ProductionStage nextStage, DateTime now)
    {
        if (nextStage == _stage)
        {
            return;
        }

        var previousStage = _stage;
        if (_history.Count > 0)
        {
            var last = _history[^1];
            if (last.EndedAt is null)
            {
                last.EndedAt = now;
            }
        }

        if (nextStage.IsActiveStage() && !previousStage.IsActiveStage())
        {
            _cycleStartedAt = now;
            _cycleCompletedAt = null;
        }
        else if (nextStage == ProductionStage.Completed)
        {
            _cycleCompletedAt = now;
        }

        _stage = nextStage;
        _stageEnteredAt = now;
        _history.Add(new ProductionStageRecord(nextStage, now));
        if (_history.Count > 50)
        {
            _history.RemoveAt(0);
        }
    }

    /// <summary>
    /// 构建状态提示文字。
    /// </summary>
    private static string BuildStatusMessage(
        ProductionStage stage,
        IReadOnlyList<string> activeSignals,
        bool hasSignalDefinitions,
        bool emergencyStop,
        bool systemFault)
    {
        if (emergencyStop || systemFault)
        {
            return "Process paused because of E-stop or system fault.";
        }

        if (!hasSignalDefinitions)
        {
            return "No process feedback point found; state is unknown.";
        }

        if (stage == ProductionStage.Completed)
        {
            return "Cycle completed.";
        }

        if (stage == ProductionStage.Idle)
        {
            return "Process feedback points found; no active signal at present.";
        }

        return stage switch
        {
            ProductionStage.Loading => "Loading table is arranging tubes.",
            ProductionStage.Lifting => "Lifter is picking up a tube.",
            ProductionStage.Waiting => "Waiting table is lifting for transfer.",
            ProductionStage.Mandrel => "Mandrel is being inserted.",
            ProductionStage.Feeding => "Feeding and positioning.",
            ProductionStage.Bending => activeSignals.Contains("Support Follow", StringComparer.Ordinal)
                ? "Bending in progress; support follow is active."
                : "Bending in progress.",
            ProductionStage.Receiving => "Receiving table is in position; discharging continues after clamp release.",
            ProductionStage.Unloading => "Receiving table is catching the tube and moving sideways to unload.",
            _ => "Machine idle; waiting for loading."
        };
    }

    /// <summary>
    /// 评估当前激活的工序信号。
    /// </summary>
    private static IReadOnlyList<string> EvaluateActiveSignals(IReadOnlyList<PlcTagReadResult> readings)
    {
        var active = new List<string>();
        foreach (var definition in ProductionSignalDefinitions.Defaults)
        {
            foreach (var candidate in definition.CandidateTagNames)
            {
                var reading = FindReading(readings, candidate);
                if (reading is null)
                {
                    continue;
                }

                var value = ConvertToBool(reading.EngineeringValue ?? reading.RawValue);
                if (value.HasValue && value.Value == definition.ActiveValue)
                {
                    active.Add(definition.Label);
                    break;
                }
            }
        }

        return active.Distinct(StringComparer.Ordinal).ToArray();
    }

    /// <summary>
    /// 判断是否找到了任何工序反馈点位。
    /// </summary>
    private static bool HasAnySignalDefinition(IReadOnlyList<PlcTagReadResult> readings)
    {
        return ProductionSignalDefinitions.Defaults
            .SelectMany(definition => definition.CandidateTagNames)
            .Any(candidate => FindReading(readings, candidate) is not null);
    }

    /// <summary>
    /// 读取完成数量点位。
    /// </summary>
    private static int? ReadCompletedCount(IReadOnlyList<PlcTagReadResult> readings)
    {
        foreach (var candidate in ProductionSignalDefinitions.CompletedCountCandidates)
        {
            var reading = FindReading(readings, candidate);
            if (reading is null)
            {
                continue;
            }

            var value = ConvertToDouble(reading.EngineeringValue ?? reading.RawValue);
            if (value.HasValue)
            {
                return (int)Math.Max(0, Math.Round(value.Value));
            }
        }

        return null;
    }

    /// <summary>
    /// 读取布尔型点位。
    /// </summary>
    private static bool? ReadBool(
        IReadOnlyList<PlcTagReadResult> readings,
        IEnumerable<string> candidateNames)
    {
        foreach (var candidate in candidateNames)
        {
            var reading = FindReading(readings, candidate);
            if (reading is null)
            {
                continue;
            }

            var value = ConvertToBool(reading.EngineeringValue ?? reading.RawValue);
            if (value.HasValue)
            {
                return value.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// 按点位名称查找读数。
    /// </summary>
    private static PlcTagReadResult? FindReading(
        IReadOnlyList<PlcTagReadResult> readings,
        string name)
    {
        return readings.FirstOrDefault(reading =>
            string.Equals(reading.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 把常见点位值转换为布尔值。
    /// </summary>
    private static bool? ConvertToBool(object? value)
    {
        return value switch
        {
            bool boolean => boolean,
            double number => Math.Abs(number) > 0.5,
            float number => Math.Abs(number) > 0.5f,
            int number => number != 0,
            long number => number != 0,
            short number => number != 0,
            byte number => number != 0,
            string text when bool.TryParse(text, out var parsed) => parsed,
            string text when int.TryParse(text, out var parsed) => parsed != 0,
            _ => null
        };
    }

    /// <summary>
    /// 把常见点位值转换为数值。
    /// </summary>
    private static double? ConvertToDouble(object? value)
    {
        return value switch
        {
            double number => number,
            float number => number,
            int number => number,
            long number => number,
            short number => number,
            byte number => number,
            string text when double.TryParse(text, out var parsed) => parsed,
            _ => null
        };
    }

    /// <summary>
    /// 构建当前快照副本。
    /// </summary>
    private ProductionCycleSnapshot BuildSnapshot()
    {
        return new ProductionCycleSnapshot
        {
            Stage = _stage,
            StatusMessage = _statusMessage,
            CompletedCount = _completedCount,
            CycleStartedAt = _cycleStartedAt,
            CycleCompletedAt = _cycleCompletedAt,
            StageEnteredAt = _stageEnteredAt,
            ActiveSignals = _activeSignals.ToArray(),
            HasSignalDefinitions = _hasSignalDefinitions,
            History = _history
                .Select(record => new ProductionStageRecord(record.Stage, record.StartedAt)
                {
                    EndedAt = record.EndedAt
                })
                .ToArray()
        };
    }

    /// <summary>
    /// 判断快照是否有需要通知外部的变化。
    /// </summary>
    private static bool HasChanged(ProductionCycleSnapshot oldValue, ProductionCycleSnapshot newValue)
    {
        return oldValue.Stage != newValue.Stage
               || oldValue.CompletedCount != newValue.CompletedCount
               || oldValue.StatusMessage != newValue.StatusMessage
               || oldValue.HasSignalDefinitions != newValue.HasSignalDefinitions
               || oldValue.CycleStartedAt != newValue.CycleStartedAt
               || oldValue.CycleCompletedAt != newValue.CycleCompletedAt
               || !oldValue.ActiveSignals.SequenceEqual(newValue.ActiveSignals, StringComparer.Ordinal);
    }

    /// <summary>
    /// 生成新快照并在发生有效变化时触发事件。
    /// </summary>
    private void PublishSnapshot()
    {
        var snapshot = BuildSnapshot();
        if (!HasChanged(_current, snapshot))
        {
            return;
        }

        _current = snapshot;
        StateChanged?.Invoke(this, snapshot);
    }
}
