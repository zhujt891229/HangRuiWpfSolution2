using System.Globalization;
using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 基于 SQLite 的操作日志服务：数据库持久化，内存保留最近日志，并迁移旧 operation.log。
/// </summary>
public sealed class DatabaseOperationLogService : IOperationLogService
{
    /// <summary>内存中保留的最大日志条数。</summary>
    private const int MaxMemoryEntries = 500;

    /// <summary>本地数据库服务。</summary>
    private readonly ILocalDatabase _database;

    /// <summary>认证服务，用于自动记录当前登录用户。</summary>
    private readonly IAuthService? _authService;

    /// <summary>旧版 operation.log 路径，仅用于首次迁移。</summary>
    private readonly string _legacyLogPath;

    /// <summary>线程同步锁。</summary>
    private readonly object _sync = new();

    /// <summary>内存中的日志条目（最新在前）。</summary>
    private readonly List<OperationLogEntry> _entries = new();

    /// <summary>
    /// 创建数据库日志服务。
    /// </summary>
    /// <param name="database">本地数据库服务。</param>
    /// <param name="authService">认证服务，可为空。</param>
    /// <param name="legacyLogPath">旧日志文件路径；为空时使用运行目录 logs/operation.log。</param>
    public DatabaseOperationLogService(
        ILocalDatabase database,
        IAuthService? authService = null,
        string? legacyLogPath = null)
    {
        _database = database;
        _authService = authService;
        _legacyLogPath = string.IsNullOrWhiteSpace(legacyLogPath)
            ? Path.Combine(AppContext.BaseDirectory, "logs", "operation.log")
            : legacyLogPath;

        LoadEntries();
    }

    /// <inheritdoc />
    public IReadOnlyList<OperationLogEntry> Entries
    {
        get
        {
            lock (_sync)
            {
                return _entries.ToList();
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void Log(string category, string message, string level = "Info", string? user = null)
    {
        var entry = new OperationLogEntry
        {
            Category = category,
            Message = message,
            Level = level,
            User = user ?? _authService?.CurrentUser?.DisplayName ?? "System"
        };

        try
        {
            _database.AppendLog(new OperationLogEntity
            {
                Timestamp = entry.Timestamp,
                Category = entry.Category,
                Message = entry.Message,
                Level = entry.Level,
                User = entry.User
            });
        }
        catch (Exception)
        {
            // 数据库写入失败不影响软件运行。
        }

        lock (_sync)
        {
            _entries.Insert(0, entry);
            if (_entries.Count > MaxMemoryEntries)
            {
                _entries.RemoveRange(MaxMemoryEntries, _entries.Count - MaxMemoryEntries);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>从数据库加载最近日志；为空时迁移旧文本文件。</summary>
    private void LoadEntries()
    {
        var databaseLogs = _database.GetLogs(MaxMemoryEntries);
        if (databaseLogs.Count > 0)
        {
            _entries.AddRange(databaseLogs.Select(ToEntry));
            return;
        }

        if (!File.Exists(_legacyLogPath))
        {
            return;
        }

        try
        {
            var lines = File.ReadAllLines(_legacyLogPath);
            foreach (var line in lines)
            {
                var entry = ParseLegacyLine(line);
                if (entry is null)
                {
                    continue;
                }

                _database.AppendLog(new OperationLogEntity
                {
                    Timestamp = entry.Timestamp,
                    Category = entry.Category,
                    Message = entry.Message,
                    Level = entry.Level,
                    User = entry.User
                });
                _entries.Add(entry);
            }
        }
        catch (Exception)
        {
            // 旧日志迁移失败不影响软件启动。
        }
    }

    /// <summary>解析旧 operation.log 的一行。</summary>
    /// <param name="line">日志行。</param>
    /// <returns>日志条目；格式无效时返回 null。</returns>
    private static OperationLogEntry? ParseLegacyLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        var parts = line.Split('\t');
        if (parts.Length < 5
            || !DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp))
        {
            return null;
        }

        return new OperationLogEntry
        {
            Timestamp = timestamp,
            Level = parts[1],
            User = parts[2],
            Category = parts[3],
            Message = string.Join("\t", parts.Skip(4))
        };
    }

    /// <summary>把数据库实体转换为日志条目。</summary>
    /// <param name="entity">日志实体。</param>
    /// <returns>日志条目。</returns>
    private static OperationLogEntry ToEntry(OperationLogEntity entity)
    {
        return new OperationLogEntry
        {
            Timestamp = entity.Timestamp,
            Level = entity.Level,
            User = entity.User,
            Category = entity.Category,
            Message = entity.Message
        };
    }
}
