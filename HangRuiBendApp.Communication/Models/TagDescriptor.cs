namespace HangRuiBendApp.Communication.Models;

public enum TagDataType
{
    Bit,
    Byte,
    Word,
    DWord,
    Int,
    DInt,
    Real,
    LReal
}

public enum TagAccess
{
    Read,
    Write,
    ReadWrite
}

public sealed class TagDescriptor
{
    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public TagDataType DataType { get; set; } = TagDataType.Real;

    public TagAccess Access { get; set; } = TagAccess.Read;

    public string Unit { get; set; } = string.Empty;

    public double Scale { get; set; } = 1;

    public double Offset { get; set; }

    public string Description { get; set; } = string.Empty;
}
