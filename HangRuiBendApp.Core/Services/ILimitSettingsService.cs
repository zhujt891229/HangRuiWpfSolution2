using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 限位参数服务：提供设备安全阈值配置，并支持保存修改。
/// </summary>
public interface ILimitSettingsService
{
    /// <summary>当前生效的限位参数设置。</summary>
    MachineLimitSettings Settings { get; }

    /// <summary>保存限位参数并立即生效。</summary>
    /// <param name="settings">新的限位参数。</param>
    void Save(MachineLimitSettings settings);
}
