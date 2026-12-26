using PowerRoute.Core.Models;

namespace PowerRoute.Core.Services;

public interface IPowerStateReader
{
    Task<PowerStateSnapshot> ReadAsync(CancellationToken cancellationToken = default);
}
