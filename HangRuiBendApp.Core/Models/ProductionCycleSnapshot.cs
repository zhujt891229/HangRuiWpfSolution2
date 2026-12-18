namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 当前生产节拍快照：描述当前工序阶段、激活信号、完成数量和阶段历史。
/// </summary>
public sealed class ProductionCycleSnapshot
{
    /// <summary>当前工序阶段。</summary>
    public ProductionStage Stage { get; init; }

    /// <summary>当前工序阶段中文名称。</summary>
    public string StageName => Stage.ToDisplayName();

    /// <summary>当前是否处于活动生产工序。</summary>
    public bool IsActive => Stage.IsActiveStage();

    /// <summary>当前是否已完成单件生产。</summary>
    public bool IsCompleted => Stage == ProductionStage.Completed;

    /// <summary>状态提示文字。</summary>
    public string StatusMessage { get; init; } = string.Empty;

    /// <summary>生产完成数量。</summary>
    public int CompletedCount { get; init; }

    /// <summary>本件生产开始时间。</summary>
    public DateTime? CycleStartedAt { get; init; }

    /// <summary>本件生产完成时间。</summary>
    public DateTime? CycleCompletedAt { get; init; }

    /// <summary>当前阶段进入时间。</summary>
    public DateTime? StageEnteredAt { get; init; }

    /// <summary>当前阶段已持续时间。</summary>
    public TimeSpan StageElapsed => StageEnteredAt is null
        ? TimeSpan.Zero
        : DateTime.Now - StageEnteredAt.Value;

    /// <summary>本件生产已持续时间。</summary>
    public TimeSpan CycleElapsed
    {
        get
        {
            if (CycleStartedAt is null)
            {
                return TimeSpan.Zero;
            }

            var end = CycleCompletedAt ?? DateTime.Now;
            return end < CycleStartedAt.Value ? TimeSpan.Zero : end - CycleStartedAt.Value;
        }
    }

    /// <summary>当前激活的工序反馈信号名称。</summary>
    public IReadOnlyList<string> ActiveSignals { get; init; } = Array.Empty<string>();

    /// <summary>是否找到了任何配置的工序反馈点位。</summary>
    public bool HasSignalDefinitions { get; init; }

    /// <summary>最近的阶段停留记录。</summary>
    public IReadOnlyList<ProductionStageRecord> History { get; init; } = Array.Empty<ProductionStageRecord>();
}
