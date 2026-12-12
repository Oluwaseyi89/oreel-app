using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed record CreateProductCommand(
    string Name,
    string Brand,
    string Category,
    string Silhouette,
    string Description,
    IReadOnlyList<string> Details,
    bool IsHazmat = false,
    bool IsLimited = false,
    string? Slug = null);

public sealed class CreateProduct(IProductRepository products, ITaxonomyRepository taxonomy, ICatalogUnitOfWork unitOfWork)
{
    /// <returns>The new product's slug.</returns>
    public async Task<Result<string>> HandleAsync(CreateProductCommand command, CancellationToken cancellationToken)
    {
        var category = await taxonomy.FindCategoryAsync(command.Category, cancellationToken);
        if (category is null)
        {
            return CatalogErrors.CategoryNotFound(command.Category);
        }

        var brand = await taxonomy.GetOrAddBrandAsync(command.Brand, cancellationToken);
        var created = Product.Create(new NewProduct(
            command.Name,
            brand.Id,
            category.Id,
            command.Silhouette,
            command.Description,
            command.Details,
            command.IsHazmat ? ShippingClass.Hazmat : ShippingClass.Standard,
            command.IsLimited,
            command.Slug));

        if (created.IsFailure)
        {
            return created.Error;
        }

        if (await products.SlugExistsAsync(created.Value.Slug, cancellationToken))
        {
            return CatalogErrors.SlugTaken;
        }

        products.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return created.Value.Slug;
    }
}
