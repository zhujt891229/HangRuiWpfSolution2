using System.Text;
using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public sealed class FileOperationLogService : IOperationLogService
{
    private const int MaxMemoryEntries = 500;
    private readonly object _sync = new();
    private readonly string _filePath;
    private readonly List<OperationLogEntry> _entries = new();
    private readonly IAuthService? _authService;

    public FileOperationLogService(string filePath, IAuthService? authService = null)
    {
        _filePath = filePath;
        _authService = authService;

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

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

    public event EventHandler? Changed;

    public void Log(string category, string message, string level = "信息", string? user = null)
    {
        var entry = new OperationLogEntry
        {
            Category = category,
            Message = message,
            Level = level,
            User = user ?? _authService?.CurrentUser?.DisplayName ?? "系统"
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

    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
