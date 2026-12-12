using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed record AddVariantCommand(
    string ProductSlug,
    string Sku,
    string Color,
    string Size,
    long PriceCents,
    long? CompareAtCents,
    int Stock);

public sealed class AddVariant(IProductRepository products, ICatalogUnitOfWork unitOfWork)
{
    /// <returns>The new variant's id.</returns>
    public async Task<Result<Guid>> HandleAsync(AddVariantCommand command, CancellationToken cancellationToken)
    {
        var product = await products.FindBySlugAsync(command.ProductSlug, cancellationToken);
        if (product is null)
        {
            return CatalogErrors.ProductNotFound(command.ProductSlug);
        }

        var variant = product.AddVariant(new NewVariant(
            command.Sku, command.Color, command.Size, command.PriceCents, command.CompareAtCents, command.Stock));
        if (variant.IsFailure)
        {
            return variant.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return variant.Value.Id;
    }
}
