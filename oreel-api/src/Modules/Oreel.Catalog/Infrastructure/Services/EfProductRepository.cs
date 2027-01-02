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

    /// <summary>Upserts atomically so concurrent products introducing the same brand don't collide.</summary>
    public async Task<Brand> GetOrAddBrandAsync(string name, CancellationToken cancellationToken)
    {
        var candidate = new Brand(name);
        if (db.Brands.Local.FirstOrDefault(b => b.Slug == candidate.Slug) is { } tracked)
        {
            return tracked;
        }

        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO oreel_catalog.brands (id, name, slug, created_at) VALUES ({candidate.Id}, {candidate.Name}, {candidate.Slug}, {candidate.CreatedAt}) ON CONFLICT (slug) DO NOTHING",
            cancellationToken);
        return await db.Brands.FirstAsync(b => b.Slug == candidate.Slug, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
