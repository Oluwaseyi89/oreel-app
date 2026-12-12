using Microsoft.EntityFrameworkCore;
using Oreel.Catalog.Application;
using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Infrastructure;

internal sealed class EfProductRepository(CatalogDbContext db) : IProductRepository, ITaxonomyRepository, ICatalogUnitOfWork
{
    private IQueryable<Product> Products => db.Products.Include(p => p.Variants);

    public Task<Product?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Products.FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

    public Task<Product?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Product?> FindByVariantIdAsync(Guid variantId, CancellationToken cancellationToken) =>
        Products.FirstOrDefaultAsync(p => p.Variants.Any(v => v.Id == variantId), cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        db.Products.AnyAsync(p => p.Slug == slug, cancellationToken);

    public void Add(Product product) => db.Products.Add(product);

    public Task<Category?> FindCategoryAsync(string slug, CancellationToken cancellationToken) =>
        db.Categories.FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);

    public async Task<Brand> GetOrAddBrandAsync(string name, CancellationToken cancellationToken)
    {
        var slug = Oreel.SharedKernel.Slug.From(name);
        var brand = db.Brands.Local.FirstOrDefault(b => b.Slug == slug)
            ?? await db.Brands.FirstOrDefaultAsync(b => b.Slug == slug, cancellationToken);
        if (brand is null)
        {
            brand = new Brand(name);
            db.Brands.Add(brand);
        }

        return brand;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
