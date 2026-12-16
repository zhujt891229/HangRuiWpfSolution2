using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 限位参数服务：提供设备安全阈值配置。
/// </summary>
public interface ILimitSettingsService
{
    /// <summary>当前生效的限位参数设置。</summary>
    MachineLimitSettings Settings { get; }
}
