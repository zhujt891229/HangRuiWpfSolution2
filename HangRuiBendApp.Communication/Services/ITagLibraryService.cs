using HangRuiBendApp.Communication.Models;

namespace HangRuiBendApp.Communication.Services;

/// <summary>
/// 全量点位资产库服务：管理从 WinCC 导出的全部点位及其功能分组。
/// </summary>
public interface ITagLibraryService
{
    /// <summary>全量点位清单。</summary>
    IReadOnlyList<TagDescriptor> Tags { get; }

    /// <summary>连接参数（默认值为占位，需现场确认）。</summary>
    PlcConnectionSettings? Connection { get; }

    /// <summary>分组清单。</summary>
    IReadOnlyList<TagGroupInfo> Groups { get; }

    /// <summary>按分组名称获取点位。</summary>
    /// <param name="group">分组名称。</param>
    /// <returns>该分组下的点位列表。</returns>
    IReadOnlyList<TagDescriptor> GetTagsByGroup(string group);

    /// <summary>按名称查找点位。</summary>
    /// <param name="name">点位名称。</param>
    /// <returns>找到返回点位，否则返回 null。</returns>
    TagDescriptor? Find(string name);

    /// <summary>重新加载资产库文件。</summary>
    void Reload();

    /// <summary>保存连接参数到 connections.json。</summary>
    /// <param name="settings">新的连接参数。</param>
    void SaveConnection(PlcConnectionSettings settings);
}
