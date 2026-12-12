using Microsoft.EntityFrameworkCore;
using Oreel.Catalog.Application;
using Oreel.Catalog.Domain;
using Oreel.Common.Paging;

namespace Oreel.Catalog.Infrastructure;

internal sealed class EfCatalogReader(CatalogDbContext db) : ICatalogReader
{
    /// <summary>Member-init (not positional) so EF can keep filtering after the projection.</summary>
    private sealed class Row
    {
        public required Product Product { get; init; }
        public required string Brand { get; init; }
        public required string Category { get; init; }
        public required string Department { get; init; }
    }

    public async Task<IReadOnlyList<DepartmentView>> GetDepartmentsAsync(CancellationToken cancellationToken)
    {
        var departments = await db.Departments.AsNoTracking().OrderBy(d => d.SortOrder).ToListAsync(cancellationToken);
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync(cancellationToken);
        return departments
            .Select(d => new DepartmentView(d, categories.Where(c => c.DepartmentId == d.Id).ToList()))
            .ToList();
    }

    public async Task<PagedResult<ProductView>> BrowseAsync(ProductFilter filter, CancellationToken cancellationToken)
    {
        var rows = Published();

        if (filter.Department is { } department)
        {
            rows = rows.Where(r => r.Department == department);
        }

        if (filter.Category is { } category)
        {
            rows = rows.Where(r => r.Category == category);
        }

        if (filter.Search is { } search)
        {
            var pattern = $"%{EscapeLike(search)}%";
            rows = rows.Where(r => EF.Functions.ILike(r.Product.Name, pattern, "\\") || EF.Functions.ILike(r.Brand, pattern, "\\"));
        }

        var total = await rows.CountAsync(cancellationToken);
        var page = await Sort(rows, filter.Sort)
            .Skip(filter.Page.Skip)
            .Take(filter.Page.PageSize)
            .Select(r => new { r.Product.Id, r.Brand, r.Category, r.Department })
            .ToListAsync(cancellationToken);

        var ids = page.Select(p => p.Id).ToList();
        var products = await db.Products.AsNoTracking()
            .Include(p => p.Variants)
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var items = page.Select(p => new ProductView(products[p.Id], p.Brand, p.Category, p.Department)).ToList();
        return new PagedResult<ProductView>(items, filter.Page.Page, filter.Page.PageSize, total);
    }

    public async Task<ProductView?> FindBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var row = await Published()
            .Where(r => r.Product.Slug == slug)
            .Select(r => new { r.Product.Id, r.Brand, r.Category, r.Department })
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var product = await db.Products.AsNoTracking().Include(p => p.Variants).SingleAsync(p => p.Id == row.Id, cancellationToken);
        return new ProductView(product, row.Brand, row.Category, row.Department);
    }

    private IQueryable<Row> Published() =>
        from p in db.Products.AsNoTracking()
        join c in db.Categories on p.CategoryId equals c.Id
        join d in db.Departments on c.DepartmentId equals d.Id
        join b in db.Brands on p.BrandId equals b.Id
        where p.Status == ProductStatus.Published
        select new Row { Product = p, Brand = b.Name, Category = c.Slug, Department = d.Slug };

    private static IOrderedQueryable<Row> Sort(IQueryable<Row> rows, ProductSort sort) => (sort switch
    {
        ProductSort.Newest => rows.OrderByDescending(r => r.Product.PublishedAt),
        ProductSort.PriceAsc => rows.OrderBy(r => r.Product.FromPriceCents),
        ProductSort.PriceDesc => rows.OrderByDescending(r => r.Product.FromPriceCents),
        ProductSort.Rating => rows
            .OrderByDescending(r => r.Product.ReviewCount == 0 ? 0.0 : (double)r.Product.RatingSum / r.Product.ReviewCount)
            .ThenByDescending(r => r.Product.ReviewCount),
        _ => rows.OrderByDescending(r => r.Product.ReviewCount).ThenByDescending(r => r.Product.PublishedAt),
    }).ThenBy(r => r.Product.Id);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
