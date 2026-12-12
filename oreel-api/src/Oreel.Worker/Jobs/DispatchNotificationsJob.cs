using Oreel.Notifications.Application;
using Oreel.Worker.Scheduling;

namespace Oreel.Worker.Jobs;

/// <summary>Delivers notifications waiting in the outbox, retrying failures with backoff.</summary>
public sealed class DispatchNotificationsJob(DispatchNotifications useCase) : IScheduledJob
{
    public Task<int> RunAsync(CancellationToken cancellationToken) => useCase.HandleAsync(cancellationToken);
}
