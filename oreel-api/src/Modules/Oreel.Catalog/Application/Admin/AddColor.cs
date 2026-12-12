using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed record AddColorCommand(string ProductSlug, string Name, string Hex);

public sealed class AddColor(IProductRepository products, ICatalogUnitOfWork unitOfWork)
{
    public async Task<Result> HandleAsync(AddColorCommand command, CancellationToken cancellationToken)
    {
        var product = await products.FindBySlugAsync(command.ProductSlug, cancellationToken);
        if (product is null)
        {
            return CatalogErrors.ProductNotFound(command.ProductSlug);
        }

        var result = product.AddColor(command.Name, command.Hex);
        if (result.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
