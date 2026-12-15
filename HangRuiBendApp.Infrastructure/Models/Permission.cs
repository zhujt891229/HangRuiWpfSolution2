namespace HangRuiBendApp.Infrastructure.Models;

[Flags]
public enum Permission
{
    None = 0,
    ManualControl = 1,
    EditRecipe = 2,
    DownloadRecipe = 4,
    AlarmAcknowledge = 8,
    SystemSettings = 16,
    All = ManualControl | EditRecipe | DownloadRecipe | AlarmAcknowledge | SystemSettings
}
