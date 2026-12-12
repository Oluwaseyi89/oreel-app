using Oreel.Catalog.Contracts;
using Oreel.EventBus;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

/// <summary>Applies payment outcomes to orders. Safe to receive the same event more than once.</summary>
public sealed class PaymentOutcomeHandlers(IOrderRepository orders, IOrdersUnitOfWork unitOfWork, IInventory inventory, IClock clock)
    : IDomainEventHandler<PaymentSucceeded>, IDomainEventHandler<PaymentFailed>, IDomainEventHandler<PaymentRefunded>
{
    public async Task HandleAsync(PaymentSucceeded domainEvent, CancellationToken cancellationToken)
    {
        var order = await orders.FindByIdAsync(domainEvent.OrderId, cancellationToken);
        if (order is null)
        {
            return;
        }

        if (order.Status == OrderStatus.Pending)
        {
            order.StartPayment(clock.UtcNow);
        }

        if (order.MarkPaid(clock.UtcNow).IsFailure)
        {
            return;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await inventory.CommitAsync(order.Id, cancellationToken);
    }

    public async Task HandleAsync(PaymentFailed domainEvent, CancellationToken cancellationToken)
    {
        var order = await orders.FindByIdAsync(domainEvent.OrderId, cancellationToken);
        if (order is null || order.Cancel($"Payment failed: {domainEvent.Reason}", clock.UtcNow).IsFailure)
        {
            return;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await inventory.ReleaseAsync(order.Id, cancellationToken);
    }

    public async Task HandleAsync(PaymentRefunded domainEvent, CancellationToken cancellationToken)
    {
        var order = await orders.FindByIdAsync(domainEvent.OrderId, cancellationToken);
        if (order is null || order.Refund(clock.UtcNow).IsFailure)
        {
            return;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
