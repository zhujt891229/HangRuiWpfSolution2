using System.Text.Json;
using System.Text.Json.Serialization;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 报警服务实现：监听设备状态变化生成报警，并把报警历史持久化到 SQLite 数据库。
/// 支持历史查询、确认审计与统计；旧 JSONL 文件在首次启动时自动迁移入库。
/// </summary>
public sealed class AlarmService : IAlarmService
{
    /// <summary>JSON 序列化配置。</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>设备状态服务。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>当前用户名称提供者，用于记录确认人；可为空。</summary>
    private readonly Func<string>? _currentUserProvider;

    /// <summary>本地数据库服务；为空时回退到按天 JSONL 文件归档。</summary>
    private readonly ILocalDatabase? _database;

    /// <summary>旧报警历史文件目录，仅用于数据库首次启动时的迁移。</summary>
    private readonly string _historyDirectory;

    /// <summary>内存锁，保护报警集合的并发访问。</summary>
    private readonly object _sync = new();

    /// <summary>当前激活报警。</summary>
    private readonly List<AlarmRecord> _active = new();

    /// <summary>最近一段时间的报警历史（内存缓存）。</summary>
    private readonly List<AlarmRecord> _history = new();

    /// <summary>上一次设备状态，用于识别故障进入/离开边沿。</summary>
    private MachineOperatingState _lastState = MachineOperatingState.Disconnected;

    /// <summary>
    /// 创建报警服务。
    /// </summary>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="historyDirectory">旧报警历史文件目录，可为空。</param>
    /// <param name="currentUserProvider">当前用户名称提供者，可为空。</param>
    /// <param name="database">本地数据库服务；为空时回退到 JSONL 文件归档。</param>
    public AlarmService(
        IMachineStateService machineStateService,
        string? historyDirectory = null,
        Func<string>? currentUserProvider = null,
        ILocalDatabase? database = null)
    {
        _machineStateService = machineStateService;
        _currentUserProvider = currentUserProvider;
        _database = database;
        _historyDirectory = historyDirectory ?? Path.Combine(AppContext.BaseDirectory, "logs", "alarms");

        if (_database is not null)
        {
            LoadFromDatabase();
        }
        else
        {
            Directory.CreateDirectory(_historyDirectory);
            LoadRecentHistory();
        }

        _machineStateService.StateChanged += OnMachineStateChanged;
    }

    /// <summary>当前活动报警。</summary>
    public IReadOnlyList<AlarmRecord> ActiveAlarms
    {
        get { lock (_sync) { return _active.ToList(); } }
    }

    /// <summary>历史报警（最新在前）。</summary>
    public IReadOnlyList<AlarmRecord> History
    {
        get { lock (_sync) { return _history.OrderByDescending(item => item.OccurredAt).ToList(); } }
    }

    /// <summary>报警变化事件。</summary>
    public event EventHandler? Changed;

    /// <summary>确认指定报警。</summary>
    /// <param name="id">报警唯一标识。</param>
    public void Acknowledge(Guid id)
    {
        var changed = false;
        lock (_sync)
        {
            var alarm = _active.Concat(_history).FirstOrDefault(item => item.Id == id);
            if (alarm is not null && alarm.AcknowledgedAt is null)
            {
                alarm.AcknowledgedAt = DateTime.Now;
                alarm.AcknowledgedBy = _currentUserProvider?.Invoke() ?? "System";
                PersistAlarm(alarm);
                changed = true;
            }
        }

        if (changed)
        {
            RaiseChanged();
        }
    }

    /// <summary>确认全部活动报警。</summary>
    public void AcknowledgeAllActive()
    {
        var changed = false;
        lock (_sync)
        {
            foreach (var alarm in _active.Where(item => item.AcknowledgedAt is null))
            {
                alarm.AcknowledgedAt = DateTime.Now;
                alarm.AcknowledgedBy = _currentUserProvider?.Invoke() ?? "System";
                PersistAlarm(alarm);
                changed = true;
            }
        }

        if (changed)
        {
            RaiseChanged();
        }
    }

    /// <summary>清除已恢复的历史报警（同时删除数据库中的非活动记录）。</summary>
    public void ClearHistory()
    {
        int removed;
        lock (_sync)
        {
            removed = _history.RemoveAll(item => !item.IsActive);
            try
            {
                _database?.DeleteInactiveAlarms();
            }
            catch (Exception)
            {
                // 数据库清理失败不影响内存状态。
            }
        }

        if (removed > 0)
        {
            RaiseChanged();
        }
    }

    /// <summary>按条件查询历史报警。</summary>
    /// <param name="from">起始时间。</param>
    /// <param name="to">结束时间。</param>
    /// <param name="level">级别筛选。</param>
    /// <param name="keyword">关键字筛选。</param>
    /// <returns>查询结果，最新在前。</returns>
    public IReadOnlyList<AlarmRecord> Query(DateTime? from, DateTime? to, AlarmLevel? level, string? keyword)
    {
        lock (_sync)
        {
            var query = _history.Where(item => item.OccurredAt >= (from ?? DateTime.MinValue))
                                .Where(item => item.OccurredAt <= (to ?? DateTime.MaxValue));

            if (level.HasValue)
            {
                query = query.Where(item => item.Level == level.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(item =>
                    item.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || item.Message.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            return query.OrderByDescending(item => item.OccurredAt).ToList();
        }
    }

    /// <summary>获取报警统计。</summary>
    /// <returns>报警统计信息。</returns>
    public AlarmStatistics GetStatistics()
    {
        lock (_sync)
        {
            return new AlarmStatistics
            {
                ActiveCount = _active.Count,
                TotalCount = _history.Count,
                InfoCount = _history.Count(item => item.Level == AlarmLevel.Info),
                WarningCount = _history.Count(item => item.Level == AlarmLevel.Warning),
                FaultCount = _history.Count(item => item.Level == AlarmLevel.Fault),
                UnacknowledgedCount = _active.Count(item => item.AcknowledgedAt is null)
            };
        }
    }

    /// <summary>设备状态变化回调。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="snapshot">设备状态快照。</param>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        var changed = false;
        lock (_sync)
        {
            if (snapshot.State == MachineOperatingState.Fault && _lastState != MachineOperatingState.Fault)
            {
                var alarm = new AlarmRecord
                {
                    Code = string.IsNullOrWhiteSpace(snapshot.FaultCode)
                        ? snapshot.EmergencyStop ? "E-STOP" : "FAULT"
                        : snapshot.FaultCode,
                    Level = AlarmLevel.Fault,
                    Message = string.IsNullOrWhiteSpace(snapshot.FaultReason)
                        ? snapshot.OperationStep
                        : snapshot.FaultReason,
                    Area = snapshot.EmergencyStop ? "Safety Circuit" : "Device",
                    Source = "PLC"
                };

                _active.Add(alarm);
                _history.Insert(0, alarm);
                PersistAlarm(alarm);
                changed = true;
            }
            else if (snapshot.State != MachineOperatingState.Fault
                     && _active.Count > 0
                     && (_lastState == MachineOperatingState.Fault
                         || _lastState == MachineOperatingState.Disconnected))
            {
                // 设备从故障或未连接恢复到正常状态时，把残留的活动报警标记为已恢复。
                var now = DateTime.Now;
                foreach (var alarm in _active)
                {
                    alarm.IsActive = false;
                    alarm.ClearedAt = now;
                    PersistAlarm(alarm);
                }

                _active.Clear();
                changed = true;
            }

            _lastState = snapshot.State;
        }

        // 仅报警数据实际变化时才通知订阅者，避免 PLC 周期轮询导致界面高频无效刷新。
        if (changed)
        {
            RaiseChanged();
        }
    }

    /// <summary>从数据库加载报警历史；首次启动时迁移旧 JSONL 归档入库。</summary>
    private void LoadFromDatabase()
    {
        var marker = Path.Combine(_historyDirectory, ".migrated");
        if (!File.Exists(marker))
        {
            MigrateLegacyHistory();
            try
            {
                Directory.CreateDirectory(_historyDirectory);
                File.WriteAllText(marker, DateTime.Now.ToString("O"));
            }
            catch (Exception)
            {
                // 迁移标记写入失败不影响运行，最多导致下次重复迁移（按 Id 幂等）。
            }
        }

        foreach (var entity in _database!.GetAlarms())
        {
            var record = ToRecord(entity);
            _history.Add(record);
            if (record.IsActive)
            {
                _active.Add(record);
            }
        }
    }

    /// <summary>把旧 JSONL/JSON 归档迁移到数据库，按 Id 去重取最新状态。</summary>
    private void MigrateLegacyHistory()
    {
        if (!Directory.Exists(_historyDirectory))
        {
            return;
        }

        var files = Directory.GetFiles(_historyDirectory, "alarms-*.json*")
            .OrderBy(file => file, StringComparer.OrdinalIgnoreCase);

        var latestById = new Dictionary<Guid, AlarmRecord>();
        foreach (var file in files)
        {
            foreach (var record in ReadAlarmFile(file))
            {
                if (!latestById.TryGetValue(record.Id, out var existing) || IsNewer(record, existing))
                {
                    latestById[record.Id] = record;
                }
            }
        }

        foreach (var record in latestById.Values.OrderBy(item => item.OccurredAt))
        {
            _database!.UpsertAlarm(ToEntity(record));
        }
    }

    /// <summary>把报警记录转换为数据库实体。</summary>
    private static AlarmEntity ToEntity(AlarmRecord record) => new()
    {
        Id = record.Id.ToString(),
        Code = record.Code,
        Level = record.Level.ToString(),
        Message = record.Message,
        IsActive = record.IsActive,
        OccurredAt = record.OccurredAt,
        ClearedAt = record.ClearedAt,
        AcknowledgedAt = record.AcknowledgedAt,
        AcknowledgedBy = record.AcknowledgedBy,
        Area = record.Area,
        Source = record.Source
    };

    /// <summary>把数据库实体转换为报警记录。</summary>
    private static AlarmRecord ToRecord(AlarmEntity entity) => new()
    {
        Id = Guid.TryParse(entity.Id, out var id) ? id : Guid.NewGuid(),
        Code = entity.Code,
        Level = Enum.TryParse<AlarmLevel>(entity.Level, out var level) ? level : AlarmLevel.Fault,
        Message = entity.Message,
        IsActive = entity.IsActive,
        OccurredAt = entity.OccurredAt,
        ClearedAt = entity.ClearedAt,
        AcknowledgedAt = entity.AcknowledgedAt,
        AcknowledgedBy = entity.AcknowledgedBy,
        Area = entity.Area,
        Source = entity.Source
    };

    /// <summary>加载最近 7 天的报警历史到内存，兼容旧 JSON 与新 JSONL 文件（无数据库时的回退路径）。</summary>
    private void LoadRecentHistory()
    {
        if (!Directory.Exists(_historyDirectory))
        {
            return;
        }

        var threshold = DateTime.Now.AddDays(-7);
        var files = Directory.GetFiles(_historyDirectory, "alarms-*.json*")
            .Where(file => File.GetLastWriteTime(file) >= threshold)
            .OrderBy(file => file, StringComparer.OrdinalIgnoreCase);

        var latestById = new Dictionary<Guid, AlarmRecord>();
        foreach (var file in files)
        {
            foreach (var record in ReadAlarmFile(file))
            {
                if (!latestById.TryGetValue(record.Id, out var existing) || IsNewer(record, existing))
                {
                    latestById[record.Id] = record;
                }
            }
        }

        foreach (var record in latestById.Values.OrderBy(item => item.OccurredAt))
        {
            _history.Add(record);
            if (record.IsActive)
            {
                _active.Add(record);
            }
        }
    }

    /// <summary>读取单个报警文件，兼容 JSONL 与旧 JSON 数组。</summary>
    private IReadOnlyList<AlarmRecord> ReadAlarmFile(string path)
    {
        var result = new List<AlarmRecord>();

        try
        {
            if (path.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var line in File.ReadLines(path))
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    var record = JsonSerializer.Deserialize<AlarmRecord>(line, JsonOptions);
                    if (record is not null)
                    {
                        result.Add(record);
                    }
                }

                return result;
            }

            var records = JsonSerializer.Deserialize<List<AlarmRecord>>(File.ReadAllText(path), JsonOptions);
            if (records is not null)
            {
                result.AddRange(records);
            }
        }
        catch (JsonException)
        {
            // 单个历史文件损坏时跳过，不影响程序启动。
        }

        return result;
    }

    /// <summary>判断候选报警记录是否比已有记录更新。</summary>
    private static bool IsNewer(AlarmRecord candidate, AlarmRecord existing)
    {
        if (candidate.OccurredAt != existing.OccurredAt)
        {
            return candidate.OccurredAt > existing.OccurredAt;
        }

        if (candidate.ClearedAt.HasValue != existing.ClearedAt.HasValue)
        {
            return candidate.ClearedAt.HasValue;
        }

        if (candidate.AcknowledgedAt.HasValue != existing.AcknowledgedAt.HasValue)
        {
            return candidate.AcknowledgedAt.HasValue;
        }

        return (candidate.ClearedAt ?? DateTime.MinValue) > (existing.ClearedAt ?? DateTime.MinValue)
               || (candidate.AcknowledgedAt ?? DateTime.MinValue) > (existing.AcknowledgedAt ?? DateTime.MinValue);
    }

    /// <summary>把单个报警持久化：有数据库时写入 Alarms 表，否则回退到当天 JSONL 文件。</summary>
    /// <param name="alarm">待写入报警。</param>
    private void PersistAlarm(AlarmRecord alarm)
    {
        try
        {
            if (_database is not null)
            {
                _database.UpsertAlarm(ToEntity(alarm));
                return;
            }

            var path = Path.Combine(_historyDirectory, $"alarms-{alarm.OccurredAt:yyyyMMdd}.jsonl");
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
            using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
            writer.WriteLine(JsonSerializer.Serialize(alarm, JsonOptions));
        }
        catch (Exception)
        {
            // 历史写入失败不影响生产运行。
        }
    }

    /// <summary>触发报警变化事件。</summary>
    private void RaiseChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
