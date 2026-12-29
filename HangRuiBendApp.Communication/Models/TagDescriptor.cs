namespace HangRuiBendApp.Communication.Models;

/// <summary>
/// PLC 点位数据类型，对应 S7 地址中的存储类型。
/// </summary>
public enum TagDataType
{
    /// <summary>位（Bool）。</summary>
    Bit,

    /// <summary>字节（Byte）。</summary>
    Byte,

    /// <summary>字（Word，16 位无符号）。</summary>
    Word,

    /// <summary>双字（DWord，32 位无符号）。</summary>
    DWord,

    /// <summary>整数（Int，16 位有符号）。</summary>
    Int,

    /// <summary>双整数（DInt，32 位有符号）。</summary>
    DInt,

    /// <summary>单精度浮点数（Real）。</summary>
    Real,

    /// <summary>双精度浮点数（LReal）。</summary>
    LReal
}

/// <summary>
/// PLC 点位访问权限，决定采集器是否读取以及界面是否允许下发写入。
/// </summary>
public enum TagAccess
{
    /// <summary>只读点位。</summary>
    Read,

    /// <summary>只写点位。</summary>
    Write,

    /// <summary>可读可写点位。</summary>
    ReadWrite
}

/// <summary>
/// PLC 点位描述：定义一个点位的地址、数据类型、读写权限与工程量换算规则。
/// </summary>
public sealed class TagDescriptor
{
    /// <summary>点位名称，作为程序中查找该点位的唯一关键字。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>PLC 绝对地址，例如 DB1.DBD20。</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>点位的数据类型。</summary>
    public TagDataType DataType { get; set; } = TagDataType.Real;

    /// <summary>点位的读写权限。</summary>
    public TagAccess Access { get; set; } = TagAccess.Read;

    /// <summary>工程单位说明。</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>工程值换算比例：工程值 = 原始值 × Scale + Offset。</summary>
    public double Scale { get; set; } = 1;

    /// <summary>工程值换算偏移量。</summary>
    public double Offset { get; set; }

    /// <summary>点位说明文字，用于界面展示。</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>点位所属功能分组，例如“弯曲数值”“P1IO表”。未分组点位为“默认”。</summary>
    public string Group { get; set; } = "Default";

    /// <summary>该点位的建议轮询周期（毫秒）；0 表示使用全局轮询周期。</summary>
    public int PollIntervalMs { get; set; }

    /// <summary>是否为高频关键点位（急停、故障等）；高频点位可单独加快采集。</summary>
    public bool IsCritical { get; set; }

    /// <summary>是否参与周期采集；只写点位通常不需要周期读取。</summary>
    public bool IsPollingEnabled { get; set; } = true;
}
