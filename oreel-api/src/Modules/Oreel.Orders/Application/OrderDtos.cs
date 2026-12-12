using Oreel.Orders.Domain;

namespace Oreel.Orders.Application;

public sealed record OrderLineDto(
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    string ProductName,
    string Brand,
    string Sku,
    string Color,
    string Size,
    int Quantity,
    long UnitPriceCents,
    long LineTotalCents,
    string Department,
    string Silhouette,
    string Tone,
    DateTimeOffset? ReturnableUntil);

public sealed record OrderStatusChangeDto(string Status, DateTimeOffset At, string? Note);

/// <summary>An order as the web app's Orders screen shows it. <see cref="Status"/> uses the shared status names.</summary>
public sealed record OrderDto(
    Guid Id,
    string Number,
    DateTimeOffset PlacedAt,
    string Status,
    string Payment,
    string Currency,
    decimal FxRate,
    long SubtotalCents,
    long ShippingCents,
    long TotalCents,
    long ChargeTotalMinor,
    ShippingAddress ShippingAddress,
    IReadOnlyList<OrderLineDto> Lines,
    string? Carrier,
    string? TrackingNumber,
    bool CanCancel,
    IReadOnlyList<OrderStatusChangeDto> History);

internal static class OrderDtoMapping
{
    public static OrderDto ToDto(this Order order) => new(
        order.Id,
        order.Number,
        order.PlacedAt,
        order.Status.ToString(),
        order.PaymentMethod.ToString().ToLowerInvariant(),
        order.Currency,
        order.FxRate,
        order.SubtotalCents,
        order.ShippingCents,
        order.TotalCents,
        order.ChargeTotalMinor,
        order.ShippingAddress,
        order.Lines.Select(l => new OrderLineDto(
            l.VariantId, l.ProductId, l.ProductSlug, l.ProductName, l.Brand, l.Sku, l.Color, l.Size, l.Quantity,
            l.UnitPriceCents, l.LineTotalCents, l.Department, l.Silhouette, l.Tone, order.ReturnableUntil(l))).ToList(),
        order.Carrier,
        order.TrackingNumber,
        order.CanBeCancelledByShopper,
        order.History.Select(h => new OrderStatusChangeDto(h.Status.ToString(), h.At, h.Note)).ToList());
}
