using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

/// <summary>Restock (positive delta) or write off (negative delta) units of one variant.</summary>
public sealed record AdjustStockCommand(Guid VariantId, int Delta);

public sealed class AdjustStock(IProductRepository products, ICatalogUnitOfWork unitOfWork)
{
    public async Task<Result> HandleAsync(AdjustStockCommand command, CancellationToken cancellationToken)
    {
        var product = await products.FindByVariantIdAsync(command.VariantId, cancellationToken);
        var variant = product?.Variants.FirstOrDefault(v => v.Id == command.VariantId);
        if (variant is null)
        {
            return CatalogErrors.VariantNotFound(command.VariantId);
        }

        var result = variant.AdjustStock(command.Delta);
        if (result.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
