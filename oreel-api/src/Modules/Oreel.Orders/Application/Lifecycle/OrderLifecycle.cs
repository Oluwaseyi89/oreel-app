using Oreel.Catalog.Contracts;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

/// <summary>Moves orders forward on behalf of the back office, or cancels them for the shopper.</summary>
public sealed class OrderLifecycle(
    IOrderRepository orders,
    IOrdersUnitOfWork unitOfWork,
    IInventory inventory,
    IPaymentService payments,
    IClock clock)
{
    public Task<Result<OrderDto>> StartFulfilmentAsync(string number, CancellationToken cancellationToken) =>
        ApplyAsync(number, order => order.StartFulfilment(clock.UtcNow), cancellationToken);

    public Task<Result<OrderDto>> ShipAsync(string number, string carrier, string trackingNumber, CancellationToken cancellationToken) =>
        ApplyAsync(number, order => order.Ship(carrier, trackingNumber, clock.UtcNow), cancellationToken);

    public Task<Result<OrderDto>> DeliverAsync(string number, CancellationToken cancellationToken) =>
        ApplyAsync(number, order => order.Deliver(clock.UtcNow), cancellationToken);

    public async Task<Result<OrderDto>> CancelByShopperAsync(string number, Guid userId, CancellationToken cancellationToken)
    {
        var order = await orders.FindByNumberAsync(number, cancellationToken);
        if (order is null || order.UserId != userId)
        {
            return OrdersErrors.OrderNotFound(number);
        }

        return await CancelAsync(order, "Cancelled by shopper", cancellationToken);
    }

    public async Task<Result<OrderDto>> CancelByAdminAsync(string number, string reason, CancellationToken cancellationToken)
    {
        var order = await orders.FindByNumberAsync(number, cancellationToken);
        return order is null ? OrdersErrors.OrderNotFound(number) : await CancelAsync(order, reason, cancellationToken);
    }

    /// <summary>Refunds the payment with the provider, then records the refund on the order.</summary>
    public async Task<Result<OrderDto>> RefundAsync(string number, CancellationToken cancellationToken)
    {
        var order = await orders.FindByNumberAsync(number, cancellationToken);
        if (order is null)
        {
            return OrdersErrors.OrderNotFound(number);
        }

        if (order.Status is not (OrderStatus.Paid or OrderStatus.Fulfilling or OrderStatus.Shipped or OrderStatus.Delivered))
        {
            return OrdersErrors.InvalidTransition(order.Status, OrderStatus.Refunded);
        }

        var refunded = await payments.RefundAsync(order.Id, cancellationToken);
        if (refunded.IsFailure)
        {
            return refunded.Error;
        }

        return await ApplyAsync(order, o => o.Refund(clock.UtcNow), cancellationToken);
    }

    private async Task<Result<OrderDto>> CancelAsync(Order order, string reason, CancellationToken cancellationToken)
    {
        if (!order.CanBeCancelledByShopper)
        {
            return OrdersErrors.CannotCancel;
        }

        var result = await ApplyAsync(order, o => o.Cancel(reason, clock.UtcNow), cancellationToken);
        if (result.IsSuccess)
        {
            await inventory.ReleaseAsync(order.Id, cancellationToken);
        }

        return result;
    }

    private async Task<Result<OrderDto>> ApplyAsync(string number, Func<Order, Result> change, CancellationToken cancellationToken)
    {
        var order = await orders.FindByNumberAsync(number, cancellationToken);
        return order is null ? OrdersErrors.OrderNotFound(number) : await ApplyAsync(order, change, cancellationToken);
    }

    private async Task<Result<OrderDto>> ApplyAsync(Order order, Func<Order, Result> change, CancellationToken cancellationToken)
    {
        var result = change(order);
        if (result.IsFailure)
        {
            return result.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }
}
