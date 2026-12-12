namespace Oreel.Catalog.Contracts;

/// <summary>Enough of a product to show it on a card in another module's response.</summary>
public sealed record ProductSummary(
    Guid ProductId,
    string Slug,
    string Name,
    string Brand,
    long FromPriceCents,
    string Silhouette,
    string Tone);
