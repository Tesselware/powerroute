namespace PowerRoute.Core.Models;

public enum PowerRuleSource
{
    Ac,
    Battery
}

public sealed class PowerRouteRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Новое правило";
    public PowerRuleSource Source { get; set; }
    public Guid TargetPlanId { get; set; }
    public string TargetPlanName { get; set; } = "План Windows";
    public bool IsEnabled { get; set; }
    public DateTimeOffset? LastMatchedAt { get; set; }

    public string SourceLabel => Source == PowerRuleSource.Ac ? "От сети" : "От батареи";
    public string Summary => $"Когда компьютер работает {SourceLabel.ToLowerInvariant()}, использовать «{TargetPlanName}».";
    public string StateLabel => IsEnabled ? "Включено" : "Пауза";
}
