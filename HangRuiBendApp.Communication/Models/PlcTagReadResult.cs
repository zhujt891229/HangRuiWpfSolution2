namespace HangRuiBendApp.Communication.Models;

public sealed record PlcTagReadResult(
    string Name,
    object? RawValue,
    double? EngineeringValue,
    string Unit,
    DateTime Timestamp);
