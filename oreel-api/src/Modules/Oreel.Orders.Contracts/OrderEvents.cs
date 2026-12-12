using Oreel.SharedKernel;

namespace Oreel.Orders.Contracts;

/// <summary>A shopper checked out. Amounts are in USD cents; the charge is in <see cref="Currency"/> minor units.</summary>
public sealed record OrderPlaced(
    Guid OrderId,
    string Number,
    Guid UserId,
    string Email,
    long TotalCents,
    string Currency,
    long ChargeTotalMinor) : DomainEvent;

/// <summary>An order moved through its lifecycle (Paid, Shipped, Delivered, Cancelled, Refunded…).</summary>
public sealed record OrderStatusChanged(
    Guid OrderId,
    string Number,
    Guid UserId,
    string Email,
    string Status,
    string? Note) : DomainEvent;
