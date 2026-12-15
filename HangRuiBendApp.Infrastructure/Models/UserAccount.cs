namespace HangRuiBendApp.Infrastructure.Models;

public sealed class UserAccount
{
    public UserAccount(string userName, string displayName, string password, UserRole role)
    {
        UserName = userName;
        DisplayName = displayName;
        Password = password;
        Role = role;
    }

    public string UserName { get; }

    public string DisplayName { get; }

    public string Password { get; }

    public UserRole Role { get; }

    public Permission Permissions => Role switch
    {
        UserRole.Administrator => Permission.All,
        UserRole.Engineer => Permission.ManualControl | Permission.EditRecipe |
                             Permission.DownloadRecipe | Permission.AlarmAcknowledge,
        _ => Permission.ManualControl | Permission.AlarmAcknowledge
    };
}
