namespace Oreel.Catalog.Domain;

/// <summary>A colour, shade (cosmetics/hair) or edition (fragrance) a product comes in.</summary>
public sealed record ProductColor(string Name, string Hex, int Position);
