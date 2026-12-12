using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed class GetProduct(ICatalogReader reader, ProductDtoMapper mapper)
{
    public async Task<Result<ProductDto>> HandleAsync(string slug, CancellationToken cancellationToken)
    {
        var view = await reader.FindBySlugAsync(slug, cancellationToken);
        return view is null ? CatalogErrors.ProductNotFound(slug) : mapper.Map(view);
    }
}
