using Oreel.Orders.Application;
using Oreel.Worker.Scheduling;

namespace Oreel.Worker.Jobs;

/// <summary>Refreshes stored exchange rates from the configured source.</summary>
public sealed class SyncFxRatesJob(SyncFxRates useCase) : IScheduledJob
{
    public Task<int> RunAsync(CancellationToken cancellationToken) => useCase.HandleAsync(cancellationToken);
}
