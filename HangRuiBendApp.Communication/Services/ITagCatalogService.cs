using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

public interface ITagCatalogService
{
    CommunicationOptions Options { get; }

    IReadOnlyList<TagDescriptor> Tags { get; }

    void Reload();
}
