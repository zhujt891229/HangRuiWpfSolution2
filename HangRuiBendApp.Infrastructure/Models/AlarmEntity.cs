using SqlSugar;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 报警历史数据库实体，对应报警中心的一条报警记录。
/// </summary>
[SugarTable("Alarms")]
public sealed class AlarmEntity
{
    /// <summary>报警记录唯一标识（AlarmRecord.Id 的字符串形式）。</summary>
    [SugarColumn(IsPrimaryKey = true, Length = 64)]
    public string Id { get; set; } = string.Empty;

    /// <summary>报警代码，与 PLC 侧上报的故障码对应。</summary>
    [SugarColumn(Length = 100)]
    public string Code { get; set; } = string.Empty;

    /// <summary>报警级别（Info / Warning / Fault 枚举名）。</summary>
    [SugarColumn(Length = 20)]
    public string Level { get; set; } = "Fault";

    /// <summary>报警的文本描述。</summary>
    [SugarColumn(ColumnDataType = "TEXT")]
    public string Message { get; set; } = string.Empty;

    /// <summary>是否仍处于激活状态。</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>报警发生时间。</summary>
    public DateTime OccurredAt { get; set; } = DateTime.Now;

    /// <summary>报警被清除的时间；未清除时为 null。</summary>
    [SugarColumn(IsNullable = true)]
    public DateTime? ClearedAt { get; set; }

    /// <summary>报警被确认的时间；未确认时为 null。</summary>
    [SugarColumn(IsNullable = true)]
    public DateTime? AcknowledgedAt { get; set; }

    /// <summary>确认该报警的操作员名称。</summary>
    [SugarColumn(Length = 100)]
    public string AcknowledgedBy { get; set; } = string.Empty;

    /// <summary>报警所属区域/设备部件。</summary>
    [SugarColumn(Length = 100)]
    public string Area { get; set; } = string.Empty;

    /// <summary>报警来源，例如 PLC、系统。</summary>
    [SugarColumn(Length = 50)]
    public string Source { get; set; } = "PLC";
}
