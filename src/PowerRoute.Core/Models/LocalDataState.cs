namespace PowerRoute.Core.Models;

public sealed class LocalDataState
{
    public AppSettings Settings { get; set; } = new();
    public List<PowerStateSnapshot> History { get; set; } = [];
}
