using Microsoft.Extensions.Options;
using Oreel.Catalog.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

/// <summary>Cancels orders whose payment never completed and returns their reserved stock.</summary>
public sealed class ExpireStaleOrders(
    IOrderRepository orders,
    IOrdersUnitOfWork unitOfWork,
    IInventory inventory,
    IClock clock,
    IOptions<OrderOptions> options)
{
    /// <returns>How many orders expired.</returns>
    public async Task<int> HandleAsync(CancellationToken cancellationToken)
    {
        var cutoff = clock.UtcNow.AddMinutes(-options.Value.PaymentWindowMinutes);
        var stale = await orders.ListAwaitingPaymentSinceAsync(cutoff, cancellationToken);
        var expired = stale.Where(order => order.Cancel("Payment window expired", clock.UtcNow).IsSuccess).ToList();
        if (expired.Count == 0)
        {
            return 0;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        foreach (var order in expired)
        {
            await inventory.ReleaseAsync(order.Id, cancellationToken);
        }

        return expired.Count;
    }
}
