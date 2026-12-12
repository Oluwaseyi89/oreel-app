using Oreel.Common.Paging;

namespace Oreel.Catalog.Application;

/// <summary>Read side of the catalog: only published products are visible.</summary>
public interface ICatalogReader
{
    Task<IReadOnlyList<DepartmentView>> GetDepartmentsAsync(CancellationToken cancellationToken);

    Task<PagedResult<ProductView>> BrowseAsync(ProductFilter filter, CancellationToken cancellationToken);

    Task<ProductView?> FindBySlugAsync(string slug, CancellationToken cancellationToken);
}
