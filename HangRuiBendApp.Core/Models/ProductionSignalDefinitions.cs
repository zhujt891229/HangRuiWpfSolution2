namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 默认工序反馈信号定义。
/// </summary>
/// <remarks>
/// 这些点位名称是根据现场描述整理的候选值，尚未全部与电气图纸核对。
/// 现场确认后应调整本文件或改为外部配置，避免把候选点误当作已确认点。
/// </remarks>
public static class ProductionSignalDefinitions
{
    /// <summary>默认信号定义集合。</summary>
    public static IReadOnlyList<ProductionSignalDefinition> Defaults { get; } = new[]
    {
        new ProductionSignalDefinition(
            ProductionStage.Loading,
            "Loading Table Has Material",
            new[] { "Loading Table Has Material", "Loading Detection", "Loading Material Detection", "Discharge In Place" }),
        new ProductionSignalDefinition(
            ProductionStage.Lifting,
            "Lifter Raised In Place",
            new[] { "Lifter Raised In Place", "Lift In Place", "Lift Cylinder In Place", "Lifter Up" }),
        new ProductionSignalDefinition(
            ProductionStage.Waiting,
            "Waiting Table Raised In Place",
            new[] { "Waiting Table Raised In Place", "Waiting Table In Place", "Secondary Lift In Place" }),
        new ProductionSignalDefinition(
            ProductionStage.Mandrel,
            "Mandrel Inserted In Place",
            new[] { "Mandrel Inserted In Place", "Mandrel Forward In Place", "Mandrel In Place" }),
        new ProductionSignalDefinition(
            ProductionStage.Feeding,
            "Feeding And Positioning Complete",
            new[] { "Feeding And Positioning Complete", "Feeding In Place", "Calibration Complete", "Positioning Complete" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "Push Bending Active",
            new[] { "Push Bending Active" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "Mold Bend Activate",
            new[] { "Mold Bend Activate" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "Cycle Enable (Push Bending Candidate)",
            new[] { "Cycle Enable" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "Support Follow",
            new[] { "Support Follow", "Half-bend Support Follow", "Swing Arm Lift Follow" }),
        new ProductionSignalDefinition(
            ProductionStage.Receiving,
            "Receiving Table In Place",
            new[] { "Receiving Table Forward In Place", "Receiving Table In Place", "Receiving In Place" }),
        new ProductionSignalDefinition(
            ProductionStage.Unloading,
            "Unloading Complete",
            new[] { "Unloading Complete", "Transfer In Place", "Receiving Table Transfer In Place" })
    };

    /// <summary>完成数量候选点位名称。</summary>
    public static IReadOnlyList<string> CompletedCountCandidates { get; } = new[]
    {
        "Production Count", "Completed Count", "Finished Quantity", "CompletedCount"
    };

    /// <summary>急停候选点位名称。</summary>
    public static IReadOnlyList<string> EmergencyStopCandidates { get; } = new[]
    {
        "E-Stop", "Console E-Stop", "E-Stop Signal"
    };

    /// <summary>系统故障候选点位名称。</summary>
    public static IReadOnlyList<string> SystemFaultCandidates { get; } = new[]
    {
        "System Fault", "Fault Main Flag", "Control Selection Module Fault Signal"
    };

    /// <summary>
    /// 阶段判定优先级：越靠后的工序越优先，避免多个持续信号同时为真时阶段停滞。
    /// </summary>
    public static IReadOnlyList<ProductionStage> StagePriority { get; } = new[]
    {
        ProductionStage.Unloading,
        ProductionStage.Receiving,
        ProductionStage.Bending,
        ProductionStage.Feeding,
        ProductionStage.Mandrel,
        ProductionStage.Waiting,
        ProductionStage.Lifting,
        ProductionStage.Loading
    };
}
