using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public interface IAlarmService
{
    IReadOnlyList<AlarmRecord> ActiveAlarms { get; }

    IReadOnlyList<AlarmRecord> History { get; }

    event EventHandler? Changed;

    void Acknowledge(Guid id);

    void AcknowledgeAllActive();

    void ClearHistory();
}
