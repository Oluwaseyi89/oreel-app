namespace Oreel.Catalog.Application;

public sealed record ColorDto(string Name, string Hex);

public sealed record VariantDto(Guid Id, string Sku, string Color, string Size, long PriceCents, long? CompareAtCents, bool InStock);

/// <summary>
/// Product as the web app renders it. <see cref="PriceCents"/> is the "from" price (cheapest variant);
/// <see cref="Variants"/> carry the exact price per colour/size.
/// </summary>
public sealed record ProductDto(
    Guid Id,
    string Slug,
    string Name,
    string Brand,
    string Department,
    string Category,
    string Silhouette,
    long PriceCents,
    long? CompareAtCents,
    IReadOnlyList<ColorDto> Colors,
    IReadOnlyList<string> Sizes,
    IReadOnlyList<VariantDto> Variants,
    string? Badge,
    string Description,
    IReadOnlyList<string> Details,
    decimal Rating,
    int ReviewCount,
    bool IsHazmat,
    bool InStock);

public sealed record CategoryDto(string Slug, string Label, string Silhouette, string Tone);

public sealed record DepartmentDto(
    string Slug,
    string Label,
    string Tagline,
    string Silhouette,
    string Tone,
    string ColorLabel,
    string SizeLabel,
    string DetailsLabel,
    string ReturnsNote,
    int ReturnWindowDays,
    IReadOnlyList<CategoryDto> Categories);
