using Oreel.Orders.Application;
using Oreel.Worker.Scheduling;

namespace Oreel.Worker.Jobs;

/// <summary>Cancels orders left unpaid past the payment window and frees their stock.</summary>
public sealed class ExpireStaleOrdersJob(ExpireStaleOrders useCase) : IScheduledJob
{
    public Task<int> RunAsync(CancellationToken cancellationToken) => useCase.HandleAsync(cancellationToken);
}
