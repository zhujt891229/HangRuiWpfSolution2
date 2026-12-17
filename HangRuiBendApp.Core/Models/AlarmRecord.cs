namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 一条报警记录，描述某次报警的编号、级别、发生时间以及处理状态。
/// </summary>
public sealed class AlarmRecord
{
    /// <summary>报警记录的唯一标识，创建时自动生成。</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>报警代码，与 PLC 侧上报的故障码对应。</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>报警级别。</summary>
    public AlarmLevel Level { get; init; } = AlarmLevel.Fault;

    /// <summary>报警的文本描述，用于界面显示。</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>报警是否仍处于激活状态；为 false 表示已经恢复。</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>报警发生时间。</summary>
    public DateTime OccurredAt { get; init; } = DateTime.Now;

    /// <summary>报警被清除的时间；未清除时为 null。</summary>
    public DateTime? ClearedAt { get; set; }

    /// <summary>报警被确认（人工知悉）的时间；未确认时为 null。</summary>
    public DateTime? AcknowledgedAt { get; set; }

    /// <summary>确认该报警的操作员名称。</summary>
    public string AcknowledgedBy { get; set; } = string.Empty;

    /// <summary>报警所属区域/设备部件，例如“弯曲轴”“上料”。</summary>
    public string Area { get; set; } = string.Empty;

    /// <summary>报警来源，例如“PLC”“系统”。</summary>
    public string Source { get; set; } = "PLC";
}
