using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

/// <summary>
/// 点位目录服务：提供通信配置与 PLC 点位清单。
/// </summary>
public interface ITagCatalogService
{
    /// <summary>完整的通信配置（连接参数 + 点位目录）。</summary>
    CommunicationOptions Options { get; }

    /// <summary>已配置的点位清单。</summary>
    IReadOnlyList<TagDescriptor> Tags { get; }

    /// <summary>重新加载配置文件中的通信配置。</summary>
    void Reload();
}
