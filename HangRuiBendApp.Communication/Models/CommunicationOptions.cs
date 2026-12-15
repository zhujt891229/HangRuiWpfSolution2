namespace HangRuiBendApp.Communication.Models;

public sealed class CommunicationOptions
{
    public PlcConnectionSettings Connection { get; set; } = new();

    public List<TagDescriptor> Tags { get; set; } = new();
}
