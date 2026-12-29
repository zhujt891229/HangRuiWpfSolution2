namespace HangRuiBendApp.Communication.Models;

/// <summary>
/// 单个 PLC 点位的读取结果，保留原始值与换算后的工程值。
/// </summary>
/// <param name="Name">点位名称，与点位目录中的名称一致。</param>
/// <param name="RawValue">PLC 原始读数。</param>
/// <param name="EngineeringValue">按比例与偏移换算后的工程值；无法换算时为 null。</param>
/// <param name="Unit">工程单位，例如 mm、MPa、度。</param>
/// <param name="Timestamp">读取时间戳。</param>
public sealed record PlcTagReadResult(
    string Name,
    object? RawValue,
    double? EngineeringValue,
    string Unit,
    DateTime Timestamp,
    string Group = "Default",
    bool IsChanged = true);
