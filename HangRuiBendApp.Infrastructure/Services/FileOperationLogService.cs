using System.Text;
using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 基于文件的操作日志服务：内存中保留最近若干条日志，同时以制表符分隔追加写入文本文件。
/// </summary>
public sealed class FileOperationLogService : IOperationLogService
{
    /// <summary>内存中保留的最大日志条数。</summary>
    private const int MaxMemoryEntries = 500;

    /// <summary>线程同步锁对象。</summary>
    private readonly object _sync = new();

    /// <summary>日志文件路径。</summary>
    private readonly string _filePath;

    /// <summary>内存中的日志条目集合（最新在前）。</summary>
    private readonly List<OperationLogEntry> _entries = new();

    /// <summary>认证服务，用于自动记录当前登录用户；可为空。</summary>
    private readonly IAuthService? _authService;

    /// <summary>
    /// 创建日志服务并确保日志目录存在。
    /// </summary>
    /// <param name="filePath">日志文件路径。</param>
    /// <param name="authService">认证服务，可为空。</param>
    public FileOperationLogService(
        string filePath,
        IAuthService? authService = null)
    {
        _filePath = filePath;
        _authService = authService;

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <summary>当前的日志条目集合（最新在前），返回副本以避免外部修改。</summary>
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

    /// <summary>日志集合发生变化时触发的事件。</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// 记录一条日志：写入内存并追加到日志文件。
    /// </summary>
    /// <param name="category">日志分类。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="level">日志级别，默认“Info”。</param>
    /// <param name="user">操作者名称；为空时自动取当前登录用户。</param>
    public void Log(string category, string message, string level = "Info", string? user = null)
    {
        var entry = new OperationLogEntry
        {
            Category = category,
            Message = message,
            Level = level,
            User = user ?? _authService?.CurrentUser?.DisplayName ?? "System"
        };

        lock (_sync)
        {
            _entries.Insert(0, entry);
            if (_entries.Count > MaxMemoryEntries)
            {
                _entries.RemoveRange(MaxMemoryEntries, _entries.Count - MaxMemoryEntries);
            }

            try
            {
                var line = $"{entry.Timestamp:yyyy-MM-dd HH:mm:ss}\t{entry.Level}\t{entry.User}\t{entry.Category}\t{entry.Message}";
                File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception)
            {
                // 文件写入失败不影响内存日志与软件运行。
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>清空内存中的日志条目（不删除已写入的文件内容）。</summary>
    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
