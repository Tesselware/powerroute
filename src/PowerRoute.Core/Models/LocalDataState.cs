namespace PowerRoute.Core.Models;

public sealed class LocalDataState
{
    public AppSettings Settings { get; set; } = new();
    public List<PowerStateSnapshot> History { get; set; } = [];
    public List<PowerPlanSwitchRecord> SwitchHistory { get; set; } = [];
    public List<PowerRouteRule> Rules { get; set; } = [];
    public PowerPlanBackup? LastSwitchBackup { get; set; }
}
