using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Application;

public interface ITaxonomyRepository
{
    Task<Category?> FindCategoryAsync(string slug, CancellationToken cancellationToken);

    Task<Brand> GetOrAddBrandAsync(string name, CancellationToken cancellationToken);
}
