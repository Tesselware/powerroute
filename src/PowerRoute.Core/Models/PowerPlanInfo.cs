namespace PowerRoute.Core.Models;

public sealed class PowerPlanInfo
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "План Windows";
    public bool IsActive { get; set; }

    public string IdLabel => Id.ToString();
    public string StatusLabel => IsActive ? "Активен" : "Доступен";
}
