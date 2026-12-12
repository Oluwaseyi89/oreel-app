using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed class PublishProduct(IProductRepository products, ICatalogUnitOfWork unitOfWork, IClock clock)
{
    public async Task<Result> HandleAsync(string slug, CancellationToken cancellationToken)
    {
        var product = await products.FindBySlugAsync(slug, cancellationToken);
        if (product is null)
        {
            return CatalogErrors.ProductNotFound(slug);
        }

        var result = product.Publish(clock);
        if (result.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
