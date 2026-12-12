namespace Oreel.Orders.Domain;

/// <summary>A purchased variant, snapshotted at checkout so later catalog edits never change the order.</summary>
public sealed record OrderLine(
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
    string Department,
    int ReturnWindowDays,
    bool IsHazmat,
    string Silhouette,
    string Tone)
{
    public long LineTotalCents => UnitPriceCents * Quantity;
}
