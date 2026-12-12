namespace Oreel.Orders.Domain;

public sealed record OrderStatusChange(OrderStatus Status, DateTimeOffset At, string? Note);
