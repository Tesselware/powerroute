namespace PowerRoute.Core.Models;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Light";
    public bool StartWithWindows { get; set; }
    public bool KeepInTray { get; set; } = true;
    public bool NotificationsEnabled { get; set; } = true;
}
