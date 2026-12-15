using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public interface IOperationLogService
{
    IReadOnlyList<OperationLogEntry> Entries { get; }

    event EventHandler? Changed;

    void Log(string category, string message, string level = "信息", string? user = null);

    void Clear();
}
