namespace PowerRoute.Core.Models;

public sealed class PowerPlanBackup
{
    public Guid PreviousPlanId { get; set; }
    public string PreviousPlanName { get; set; } = "Предыдущий план";
    public Guid AppliedPlanId { get; set; }
    public string AppliedPlanName { get; set; } = "Новый план";
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsReverted { get; set; }
    public DateTimeOffset? RevertedAt { get; set; }
}
