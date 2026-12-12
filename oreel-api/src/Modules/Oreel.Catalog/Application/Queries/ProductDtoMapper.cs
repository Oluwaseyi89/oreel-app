using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed class ProductDtoMapper(IClock clock)
{
    public ProductDto Map(ProductView view)
    {
        var product = view.Product;
        var variants = product.Variants;
        var cheapest = variants.OrderBy(v => v.PriceCents).ThenBy(v => v.Position).FirstOrDefault();

        return new ProductDto(
            product.Id,
            product.Slug,
            product.Name,
            view.Brand,
            view.Department,
            view.Category,
            product.Silhouette,
            product.FromPriceCents,
            cheapest?.CompareAtCents,
            product.Colors.Select(c => new ColorDto(c.Name, c.Hex)).ToList(),
            product.Sizes,
            variants.Select(v => new VariantDto(v.Id, v.Sku, v.ColorName, v.Size, v.PriceCents, v.CompareAtCents, v.Available > 0)).ToList(),
            product.BadgeAt(clock.UtcNow)?.ToString(),
            product.Description,
            product.Details,
            product.Rating,
            product.ReviewCount,
            product.ShippingClass == ShippingClass.Hazmat,
            variants.Any(v => v.Available > 0));
    }
}
