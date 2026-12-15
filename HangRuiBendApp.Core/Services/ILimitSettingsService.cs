using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public interface ILimitSettingsService
{
    MachineLimitSettings Settings { get; }
}
