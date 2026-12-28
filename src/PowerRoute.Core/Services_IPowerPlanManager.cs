using PowerRoute.Core.Models;

namespace PowerRoute.Core.Services;

public interface IPowerPlanManager
{
    Task<IReadOnlyList<PowerPlanInfo>> GetPlansAsync(CancellationToken cancellationToken = default);
    Task<PowerPlanInfo?> GetActivePlanAsync(CancellationToken cancellationToken = default);
    Task ApplyPlanAsync(Guid planId, CancellationToken cancellationToken = default);
}
