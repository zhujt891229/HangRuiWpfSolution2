namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 一次工序阶段的停留记录，用于节拍分析与历史回放。
/// </summary>
public sealed class ProductionStageRecord
{
    /// <summary>
    /// 创建阶段记录。
    /// </summary>
    /// <param name="stage">工序阶段。</param>
    /// <param name="startedAt">进入阶段的时间。</param>
    public ProductionStageRecord(ProductionStage stage, DateTime startedAt)
    {
        Stage = stage;
        StartedAt = startedAt;
    }

    /// <summary>工序阶段。</summary>
    public ProductionStage Stage { get; }

    /// <summary>阶段显示名称。</summary>
    public string StageName => Stage.ToDisplayName();

    /// <summary>进入阶段的时间。</summary>
    public DateTime StartedAt { get; }

    /// <summary>离开阶段的时间；尚未离开时为 null。</summary>
    public DateTime? EndedAt { get; internal set; }

    /// <summary>阶段停留时长。</summary>
    public TimeSpan Duration => (EndedAt ?? DateTime.Now) - StartedAt;
}
