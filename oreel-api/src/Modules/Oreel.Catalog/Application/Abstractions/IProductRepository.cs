using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Application;

public interface IProductRepository
{
    Task<Product?> FindBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<Product?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Product?> FindByVariantIdAsync(Guid variantId, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);

    void Add(Product product);
}
