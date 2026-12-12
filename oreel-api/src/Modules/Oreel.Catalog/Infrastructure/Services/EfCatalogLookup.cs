using Microsoft.EntityFrameworkCore;
using Oreel.Catalog.Contracts;
using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Infrastructure;

internal sealed class EfCatalogLookup(CatalogDbContext db) : ICatalogLookup
{
    public async Task<IReadOnlyList<VariantSnapshot>> GetVariantsAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken)
    {
        var ids = variantIds.Distinct().ToList();
        return await (
            from v in db.Variants.AsNoTracking()
            join p in db.Products on v.ProductId equals p.Id
            join b in db.Brands on p.BrandId equals b.Id
            join c in db.Categories on p.CategoryId equals c.Id
            join d in db.Departments on c.DepartmentId equals d.Id
            where ids.Contains(v.Id)
            select new VariantSnapshot(
                v.Id,
                p.Id,
                p.Slug,
                p.Name,
                b.Name,
                v.Sku,
                v.ColorName,
                v.Size,
                v.PriceCents,
                v.CompareAtCents,
                v.StockOnHand - v.Reserved,
                p.Status == ProductStatus.Published,
                d.Slug,
                d.Returns.WindowDays,
                p.ShippingClass == ShippingClass.Hazmat,
                p.Silhouette,
                c.Tone))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductSummary>> GetProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        var ids = productIds.Distinct().ToList();
        return await Summaries().Where(s => ids.Contains(s.ProductId)).ToListAsync(cancellationToken);
    }

    public Task<ProductSummary?> FindProductAsync(string slug, CancellationToken cancellationToken) =>
        Summaries().FirstOrDefaultAsync(s => s.Slug == slug, cancellationToken);

    private IQueryable<ProductSummary> Summaries() =>
        from p in db.Products.AsNoTracking()
        join b in db.Brands on p.BrandId equals b.Id
        join c in db.Categories on p.CategoryId equals c.Id
        where p.Status == ProductStatus.Published
        select new ProductSummary(p.Id, p.Slug, p.Name, b.Name, p.FromPriceCents, p.Silhouette, c.Tone);
}
