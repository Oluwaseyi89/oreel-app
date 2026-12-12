using Oreel.Catalog.Contracts;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Application;

public sealed record CartLineDto(
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    string ProductName,
    string Brand,
    string Color,
    string Size,
    int Quantity,
    long UnitPriceCents,
    long? CompareAtCents,
    long LineTotalCents,
    bool InStock,
    bool IsHazmat,
    string Department,
    string Silhouette,
    string Tone);

public sealed record CartDto(
    Guid Id,
    IReadOnlyList<CartLineDto> Lines,
    int ItemCount,
    long SubtotalCents,
    long ShippingCents,
    long TotalCents,
    long FreeShippingThresholdCents,
    long FreeShippingRemainingCents);

/// <summary>Prices a cart from the live catalog. Lines whose product was withdrawn are left out.</summary>
public sealed class CartViewBuilder(ICatalogLookup catalog, IShippingRates shipping)
{
    public async Task<CartDto> BuildAsync(Cart cart, CancellationToken cancellationToken)
    {
        var snapshots = (await catalog.GetVariantsAsync(cart.Lines.Select(l => l.VariantId).ToList(), cancellationToken))
            .Where(s => s.IsPurchasable)
            .ToDictionary(s => s.VariantId);

        var lines = cart.Lines
            .Where(l => snapshots.ContainsKey(l.VariantId))
            .Select(l =>
            {
                var s = snapshots[l.VariantId];
                return new CartLineDto(s.VariantId, s.ProductId, s.ProductSlug, s.ProductName, s.Brand, s.Color, s.Size, l.Quantity,
                    s.PriceCents, s.CompareAtCents, s.PriceCents * l.Quantity, s.Available >= l.Quantity, s.IsHazmat, s.Department, s.Silhouette, s.Tone);
            })
            .ToList();

        var subtotal = lines.Sum(l => l.LineTotalCents);
        var quote = shipping.Quote(subtotal);
        return new CartDto(cart.Id, lines, lines.Sum(l => l.Quantity), subtotal, quote.ShippingCents, subtotal + quote.ShippingCents,
            quote.FreeOverCents, quote.FreeShippingRemainingCents);
    }
}
