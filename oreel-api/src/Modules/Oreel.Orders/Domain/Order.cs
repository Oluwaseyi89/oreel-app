using Oreel.Orders.Contracts;
using Oreel.Payments.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Orders.Domain;

public sealed record NewOrder(
    string Number,
    Guid UserId,
    string Email,
    ShippingAddress ShippingAddress,
    IReadOnlyList<OrderLine> Lines,
    long ShippingCents,
    string Currency,
    decimal FxRate,
    PaymentMethod PaymentMethod,
    DateTimeOffset PlacedAt);

/// <summary>
/// A placed order. Amounts are USD cents; <see cref="ChargeTotalMinor"/> is what the shopper pays in
/// <see cref="Currency"/>, fixed at checkout with <see cref="FxRate"/>.
/// </summary>
public sealed class Order : AggregateRoot
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Transitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.PaymentProcessing, OrderStatus.Cancelled],
        [OrderStatus.PaymentProcessing] = [OrderStatus.Paid, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Fulfilling, OrderStatus.Refunded],
        [OrderStatus.Fulfilling] = [OrderStatus.Shipped, OrderStatus.Refunded],
        [OrderStatus.Shipped] = [OrderStatus.Delivered, OrderStatus.Refunded],
        [OrderStatus.Delivered] = [OrderStatus.Refunded],
    };

    private List<OrderLine> _lines = [];
    private List<OrderStatusChange> _history = [];

    private Order() { }

    public string Number { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public string Email { get; private set; } = null!;
    public ShippingAddress ShippingAddress { get; private set; } = null!;
    public IReadOnlyList<OrderLine> Lines => _lines;
    public IReadOnlyList<OrderStatusChange> History => _history;
    public OrderStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public long SubtotalCents { get; private set; }
    public long ShippingCents { get; private set; }
    public long TotalCents { get; private set; }
    public string Currency { get; private set; } = null!;
    public decimal FxRate { get; private set; }
    public long ChargeTotalMinor { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public DateTimeOffset? ShippedAt { get; private set; }
    public DateTimeOffset? DeliveredAt { get; private set; }
    public string? Carrier { get; private set; }
    public string? TrackingNumber { get; private set; }

    public bool IsTerminal => !Transitions.ContainsKey(Status);
    public bool CanBeCancelledByShopper => Status is OrderStatus.Pending or OrderStatus.PaymentProcessing;

    public static Result<Order> Place(NewOrder spec)
    {
        if (spec.Lines.Count == 0)
        {
            return OrdersErrors.OrderEmpty;
        }

        var subtotal = spec.Lines.Sum(l => l.LineTotalCents);
        var total = subtotal + spec.ShippingCents;
        var order = new Order
        {
            Number = spec.Number,
            UserId = spec.UserId,
            Email = spec.Email,
            ShippingAddress = spec.ShippingAddress,
            _lines = [.. spec.Lines],
            _history = [new OrderStatusChange(OrderStatus.Pending, spec.PlacedAt, null)],
            Status = OrderStatus.Pending,
            PaymentMethod = spec.PaymentMethod,
            SubtotalCents = subtotal,
            ShippingCents = spec.ShippingCents,
            TotalCents = total,
            Currency = spec.Currency,
            FxRate = spec.FxRate,
            ChargeTotalMinor = (long)Math.Round(total * spec.FxRate, MidpointRounding.AwayFromZero),
            PlacedAt = spec.PlacedAt,
        };
        order.Raise(new OrderPlaced(order.Id, order.Number, order.UserId, order.Email, order.TotalCents, order.Currency, order.ChargeTotalMinor));
        return order;
    }

    public Result StartPayment(DateTimeOffset at) => MoveTo(OrderStatus.PaymentProcessing, at);

    public Result MarkPaid(DateTimeOffset at)
    {
        var moved = MoveTo(OrderStatus.Paid, at);
        if (moved.IsSuccess)
        {
            PaidAt ??= at;
        }

        return moved;
    }

    public Result StartFulfilment(DateTimeOffset at) => MoveTo(OrderStatus.Fulfilling, at);

    public Result Ship(string carrier, string trackingNumber, DateTimeOffset at)
    {
        var moved = MoveTo(OrderStatus.Shipped, at, $"{carrier} {trackingNumber}");
        if (moved.IsSuccess)
        {
            Carrier = carrier;
            TrackingNumber = trackingNumber;
            ShippedAt ??= at;
        }

        return moved;
    }

    public Result Deliver(DateTimeOffset at)
    {
        var moved = MoveTo(OrderStatus.Delivered, at);
        if (moved.IsSuccess)
        {
            DeliveredAt ??= at;
        }

        return moved;
    }

    public Result Cancel(string reason, DateTimeOffset at) => MoveTo(OrderStatus.Cancelled, at, reason);

    public Result Refund(DateTimeOffset at) => MoveTo(OrderStatus.Refunded, at);

    /// <summary>The last moment a line may be returned, once delivered; null before delivery.</summary>
    public DateTimeOffset? ReturnableUntil(OrderLine line) => DeliveredAt?.AddDays(line.ReturnWindowDays);

    private Result MoveTo(OrderStatus next, DateTimeOffset at, string? note = null)
    {
        if (Status == next)
        {
            return Result.Success();
        }

        if (!Transitions.TryGetValue(Status, out var allowed) || !allowed.Contains(next))
        {
            return OrdersErrors.InvalidTransition(Status, next);
        }

        Status = next;
        _history.Add(new OrderStatusChange(next, at, note));
        MarkUpdated();
        Raise(new OrderStatusChanged(Id, Number, UserId, Email, next.ToString(), note));
        return Result.Success();
    }
}
