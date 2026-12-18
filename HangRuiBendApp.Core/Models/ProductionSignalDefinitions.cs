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
            "上料台有料",
            new[] { "上料台有料", "上料检测", "上料物料检测", "排料到位" }),
        new ProductionSignalDefinition(
            ProductionStage.Lifting,
            "抬升机上升到位",
            new[] { "抬升机上升到位", "抬升到位", "抬升气缸到位", "抬升机上升" }),
        new ProductionSignalDefinition(
            ProductionStage.Waiting,
            "等料台抬升到位",
            new[] { "等料台抬升到位", "等料台到位", "二次抬升到位" }),
        new ProductionSignalDefinition(
            ProductionStage.Mandrel,
            "芯棒插入到位",
            new[] { "芯棒插入到位", "芯棒前进到位", "芯棒到位" }),
        new ProductionSignalDefinition(
            ProductionStage.Feeding,
            "送料定位完成",
            new[] { "送料定位完成", "送料到位", "校准完成", "定位完成" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "推弯激活",
            new[] { "推弯激活" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "模弯激活",
            new[] { "模弯激活" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "循环使能（推弯候选）",
            new[] { "循环使能" }),
        new ProductionSignalDefinition(
            ProductionStage.Bending,
            "支撑跟随",
            new[] { "支撑跟随", "半弯支撑跟随", "摆臂托举跟随" }),
        new ProductionSignalDefinition(
            ProductionStage.Receiving,
            "接料台到位",
            new[] { "接料台前进到位", "接料台到位", "接料到位" }),
        new ProductionSignalDefinition(
            ProductionStage.Unloading,
            "下料完成",
            new[] { "下料完成", "横移到位", "接料台横移到位" })
    };

    /// <summary>完成数量候选点位名称。</summary>
    public static IReadOnlyList<string> CompletedCountCandidates { get; } = new[]
    {
        "生产数量", "完成数量", "成品数量", "CompletedCount"
    };

    /// <summary>急停候选点位名称。</summary>
    public static IReadOnlyList<string> EmergencyStopCandidates { get; } = new[]
    {
        "急停", "操作台急停", "急停信号"
    };

    /// <summary>系统故障候选点位名称。</summary>
    public static IReadOnlyList<string> SystemFaultCandidates { get; } = new[]
    {
        "系统故障", "故障总标志", "控制选择模块故障信号"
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
