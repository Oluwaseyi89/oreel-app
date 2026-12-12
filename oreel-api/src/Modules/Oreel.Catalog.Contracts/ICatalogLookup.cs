namespace Oreel.Catalog.Contracts;

public interface ICatalogLookup
{
    Task<IReadOnlyList<VariantSnapshot>> GetVariantsAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductSummary>> GetProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);

    Task<ProductSummary?> FindProductAsync(string slug, CancellationToken cancellationToken);
}
