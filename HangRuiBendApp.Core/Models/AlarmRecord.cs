namespace HangRuiBendApp.Core.Models;

public sealed class AlarmRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Code { get; init; } = string.Empty;

    public AlarmLevel Level { get; init; } = AlarmLevel.Fault;

    public string Message { get; init; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime OccurredAt { get; init; } = DateTime.Now;

    public DateTime? ClearedAt { get; set; }

    public DateTime? AcknowledgedAt { get; set; }
}
