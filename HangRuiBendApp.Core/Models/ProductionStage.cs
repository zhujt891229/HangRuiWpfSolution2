namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 整机生产工序阶段。
/// </summary>
public enum ProductionStage
{
    /// <summary>尚未收到可用于判断工序的点位反馈。</summary>
    Unknown = 0,

    /// <summary>设备空闲，等待上料。</summary>
    Idle = 1,

    /// <summary>上料台排料，管料沿坡度滚动并平行排列。</summary>
    Loading = 2,

    /// <summary>抬升机取一根管料并送至等料台。</summary>
    Lifting = 3,

    /// <summary>等料台二次抬升并向送料台交接。</summary>
    Waiting = 4,

    /// <summary>芯棒机向管料内部插入芯棒。</summary>
    Mandrel = 5,

    /// <summary>送料台将管料送至折弯位并完成定位。</summary>
    Feeding = 6,

    /// <summary>PLC 执行折弯工艺。</summary>
    Bending = 7,

    /// <summary>接料平台就位，夹具松开并继续送料出料。</summary>
    Receiving = 8,

    /// <summary>接料平台接料并横向移动到下料区。</summary>
    Unloading = 9,

    /// <summary>单件生产完成。</summary>
    Completed = 10,

    /// <summary>急停或系统故障导致工序暂停。</summary>
    Fault = 11
}

/// <summary>
/// 工序阶段显示文本扩展。
/// </summary>
public static class ProductionStageExtensions
{
    /// <summary>完整生产流程的阶段顺序，不包含空闲、完成和故障状态。</summary>
    public static IReadOnlyList<ProductionStage> FlowSequence { get; } = new[]
    {
        ProductionStage.Loading,
        ProductionStage.Lifting,
        ProductionStage.Waiting,
        ProductionStage.Mandrel,
        ProductionStage.Feeding,
        ProductionStage.Bending,
        ProductionStage.Receiving,
        ProductionStage.Unloading
    };

    /// <summary>
    /// 获取工序阶段的中文名称；界面可交给本地化管理器自动翻译。
    /// </summary>
    /// <param name="stage">工序阶段。</param>
    /// <returns>中文阶段名称。</returns>
    public static string ToDisplayName(this ProductionStage stage)
    {
        return stage switch
        {
            ProductionStage.Unknown => "Unknown",
            ProductionStage.Idle => "Idle",
            ProductionStage.Loading => "Loading & Arranging",
            ProductionStage.Lifting => "Lifting / Picking",
            ProductionStage.Waiting => "Waiting Table Lift",
            ProductionStage.Mandrel => "Mandrel Insertion",
            ProductionStage.Feeding => "Feeding & Positioning",
            ProductionStage.Bending => "Bending",
            ProductionStage.Receiving => "Receiving & Discharging",
            ProductionStage.Unloading => "Transfer Unloading",
            ProductionStage.Completed => "Cycle Complete",
            ProductionStage.Fault => "Paused - Fault",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// 判断阶段是否处于正在生产的活动工序中。
    /// </summary>
    /// <param name="stage">工序阶段。</param>
    /// <returns>活动工序返回 true。</returns>
    public static bool IsActiveStage(this ProductionStage stage)
    {
        return stage is >= ProductionStage.Loading and <= ProductionStage.Unloading;
    }
}
