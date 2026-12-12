namespace Oreel.Catalog.Contracts;

/// <summary>What other modules need to price, ship and display one purchasable variant.</summary>
public sealed record VariantSnapshot(
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    string ProductName,
    string Brand,
    string Sku,
    string Color,
    string Size,
    long PriceCents,
    long? CompareAtCents,
    int Available,
    bool IsPurchasable,
    string Department,
    int ReturnWindowDays,
    bool IsHazmat,
    string Silhouette,
    string Tone);
