using Oreel.Catalog.Domain;
using Oreel.Common.Paging;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed class BrowseProducts(ICatalogReader reader, ProductDtoMapper mapper)
{
    public async Task<Result<PagedResult<ProductDto>>> HandleAsync(ProductListQuery query, CancellationToken cancellationToken)
    {
        if (!ProductSorts.TryParse(query.Sort, out var sort))
        {
            return CatalogErrors.SortInvalid;
        }

        var filter = new ProductFilter(
            Normalize(query.Q),
            Normalize(query.Department),
            Normalize(query.Category),
            sort,
            PageRequest.Create(query.Page, query.PageSize));

        var page = await reader.BrowseAsync(filter, cancellationToken);
        return new PagedResult<ProductDto>(page.Items.Select(mapper.Map).ToList(), page.Page, page.PageSize, page.TotalCount);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
