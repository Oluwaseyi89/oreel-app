using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

public sealed record NewProduct(
    string Name,
    Guid BrandId,
    Guid CategoryId,
    string Silhouette,
    string Description,
    IReadOnlyList<string> Details,
    ShippingClass ShippingClass,
    bool IsLimited = false,
    string? Slug = null);

public sealed record NewVariant(string Sku, string Color, string Size, long PriceCents, long? CompareAtCents, int Stock);

/// <summary>A sellable item. Pricing and stock live on its variants; the product carries presentation.</summary>
public sealed class Product : AggregateRoot
{
    /// <summary>How long after publishing a product shows the "New" badge.</summary>
    public const int NewForDays = 30;

    private readonly List<ProductColor> _colors = [];
    private readonly List<ProductVariant> _variants = [];

    private Product() { }

    public string Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public Guid BrandId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Silhouette { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public List<string> Details { get; private set; } = [];
    public ShippingClass ShippingClass { get; private set; }
    public bool IsLimited { get; private set; }
    public ProductStatus Status { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>Cheapest variant price, stored so listings can sort by price in the database.</summary>
    public long FromPriceCents { get; private set; }

    public int RatingSum { get; private set; }
    public int ReviewCount { get; private set; }

    public IReadOnlyList<ProductColor> Colors => _colors.OrderBy(c => c.Position).ToList();
    public IReadOnlyList<ProductVariant> Variants => _variants.OrderBy(v => v.Position).ToList();

    /// <summary>Distinct sizes, cheapest first, keeping insertion order among equal prices.</summary>
    public IReadOnlyList<string> Sizes => _variants
        .GroupBy(v => v.Size)
        .Select(g => (Size: g.Key, Price: g.Min(v => v.PriceCents), Position: g.Min(v => v.Position)))
        .OrderBy(s => s.Price).ThenBy(s => s.Position)
        .Select(s => s.Size)
        .ToList();

    public decimal Rating => ReviewCount == 0 ? 0m : Math.Round((decimal)RatingSum / ReviewCount, 1, MidpointRounding.AwayFromZero);

    public static Result<Product> Create(NewProduct spec)
    {
        if (string.IsNullOrWhiteSpace(spec.Name))
        {
            return CatalogErrors.NameRequired;
        }

        var slug = spec.Slug ?? Oreel.SharedKernel.Slug.From(spec.Name);
        if (!Oreel.SharedKernel.Slug.IsValid(slug))
        {
            return CatalogErrors.SlugInvalid;
        }

        return new Product
        {
            Slug = slug,
            Name = spec.Name.Trim(),
            BrandId = spec.BrandId,
            CategoryId = spec.CategoryId,
            Silhouette = spec.Silhouette,
            Description = spec.Description,
            Details = [.. spec.Details],
            ShippingClass = spec.ShippingClass,
            IsLimited = spec.IsLimited,
            Status = ProductStatus.Draft,
        };
    }

    public Result AddColor(string name, string hex)
    {
        if (_colors.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return CatalogErrors.ColorDuplicate;
        }

        _colors.Add(new ProductColor(name, hex, _colors.Count));
        MarkUpdated();
        return Result.Success();
    }

    public Result<ProductVariant> AddVariant(NewVariant spec)
    {
        if (_colors.All(c => !string.Equals(c.Name, spec.Color, StringComparison.OrdinalIgnoreCase)))
        {
            return CatalogErrors.ColorUnknown;
        }

        if (spec.PriceCents <= 0)
        {
            return CatalogErrors.PriceInvalid;
        }

        if (spec.CompareAtCents is { } compareAt && compareAt <= spec.PriceCents)
        {
            return CatalogErrors.CompareAtInvalid;
        }

        if (spec.Stock < 0)
        {
            return CatalogErrors.StockInvalid;
        }

        if (_variants.Any(v => string.Equals(v.Sku, spec.Sku.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return CatalogErrors.SkuDuplicate;
        }

        if (_variants.Any(v => v.ColorName == spec.Color && v.Size == spec.Size))
        {
            return CatalogErrors.OptionDuplicate;
        }

        var variant = new ProductVariant(Id, spec, _variants.Count);
        _variants.Add(variant);
        FromPriceCents = _variants.Min(v => v.PriceCents);
        MarkUpdated();
        return variant;
    }

    public Result Publish(IClock clock)
    {
        if (_variants.Count == 0)
        {
            return CatalogErrors.NoVariants;
        }

        Status = ProductStatus.Published;
        PublishedAt ??= clock.UtcNow;
        MarkUpdated();
        return Result.Success();
    }

    /// <summary>Back-dates publication, e.g. when importing an existing catalogue.</summary>
    public void PublishedOn(DateTimeOffset publishedAt)
    {
        Status = ProductStatus.Published;
        PublishedAt = publishedAt;
    }

    public void Archive()
    {
        Status = ProductStatus.Archived;
        MarkUpdated();
    }

    public void MarkLimited(bool isLimited) => IsLimited = isLimited;

    public ProductBadge? BadgeAt(DateTimeOffset now)
    {
        if (_variants.Any(v => v.IsOnSale))
        {
            return ProductBadge.Sale;
        }

        if (IsLimited)
        {
            return ProductBadge.Limited;
        }

        return PublishedAt is { } published && now - published <= TimeSpan.FromDays(NewForDays)
            ? ProductBadge.New
            : null;
    }

    public Result ApplyReview(int rating)
    {
        if (rating is < 1 or > 5)
        {
            return CatalogErrors.RatingInvalid;
        }

        RatingSum += rating;
        ReviewCount++;
        return Result.Success();
    }
}
