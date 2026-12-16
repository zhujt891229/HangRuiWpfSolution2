using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 报警服务：维护当前激活报警与历史报警，并提供确认、清除等操作。
/// </summary>
public interface IAlarmService
{
    /// <summary>当前仍处于激活状态的报警集合。</summary>
    IReadOnlyList<AlarmRecord> ActiveAlarms { get; }

    /// <summary>历史报警集合（最新在前）。</summary>
    IReadOnlyList<AlarmRecord> History { get; }

    /// <summary>报警集合发生变化时触发的事件。</summary>
    event EventHandler? Changed;

    /// <summary>
    /// 确认指定报警，表示操作员已知悉该报警。
    /// </summary>
    /// <param name="id">报警记录的唯一标识。</param>
    void Acknowledge(Guid id);

    /// <summary>批量确认所有尚未确认的激活报警。</summary>
    void AcknowledgeAllActive();

    /// <summary>清除历史记录中已经不再激活的报警。</summary>
    void ClearHistory();
}
