using Oreel.Catalog.Domain;
using Oreel.Common.Paging;

namespace Oreel.Catalog.Application;

public enum ProductSort
{
    Recommended,
    Newest,
    PriceAsc,
    PriceDesc,
    Rating,
}

public sealed record ProductFilter(string? Search, string? Department, string? Category, ProductSort Sort, PageRequest Page);

/// <summary>A product together with the names of what it belongs to.</summary>
public sealed record ProductView(Product Product, string Brand, string Category, string Department);

public sealed record DepartmentView(Department Department, IReadOnlyList<Category> Categories);
