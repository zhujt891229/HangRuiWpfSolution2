namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 工序反馈信号定义：用候选点位名称把 PLC 点位映射到工序阶段。
/// </summary>
public sealed class ProductionSignalDefinition
{
    /// <summary>
    /// 创建工序反馈信号定义。
    /// </summary>
    /// <param name="stage">对应工序阶段。</param>
    /// <param name="label">信号显示名称。</param>
    /// <param name="candidateTagNames">候选 PLC 点位名称。</param>
    /// <param name="activeValue">表示信号激活的值。</param>
    public ProductionSignalDefinition(
        ProductionStage stage,
        string label,
        IEnumerable<string> candidateTagNames,
        bool activeValue = true)
    {
        Stage = stage;
        Label = label;
        CandidateTagNames = candidateTagNames.ToArray();
        ActiveValue = activeValue;
    }

    /// <summary>对应工序阶段。</summary>
    public ProductionStage Stage { get; }

    /// <summary>信号显示名称。</summary>
    public string Label { get; }

    /// <summary>候选 PLC 点位名称；现场确认后可调整。</summary>
    public IReadOnlyList<string> CandidateTagNames { get; }

    /// <summary>表示信号激活的值。</summary>
    public bool ActiveValue { get; }
}
