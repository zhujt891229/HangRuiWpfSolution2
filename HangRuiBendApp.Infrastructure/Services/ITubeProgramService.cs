using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 管件加工程序服务：读取与保存管件加工程序。
/// </summary>
public interface ITubeProgramService
{
    /// <summary>
    /// 获取当前加工程序。
    /// </summary>
    /// <returns>当前加工程序。</returns>
    TubeProgram GetCurrentProgram();

    /// <summary>
    /// 保存加工程序。
    /// </summary>
    /// <param name="program">待保存的加工程序。</param>
    void Save(TubeProgram program);
}
