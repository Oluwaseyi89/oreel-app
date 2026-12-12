using Oreel.Catalog.Application;
using Oreel.Catalog.Domain;
using Oreel.Common.Paging;

namespace Oreel.Catalog.Tests.Application;

internal static class Catalog
{
    public static readonly Department Fragrance = new("fragrance", "Fragrance", "Eaux de parfum", "perfume", "#D9A441",
        new OptionLabels("Edition", "Volume", "Notes & wear"), new ReturnPolicy(30, "Sealed bottles return within 30 days"), 4);

    public static readonly Category Perfume = new("perfume", Fragrance.Id, "Perfume", "perfume", "#D9A441", 1);

    public static Product Perfume3Sizes()
    {
        var product = Product.Create(new NewProduct("Oud Rose", Guid.CreateVersion7(), Perfume.Id, "perfume",
            "Smoky rose.", ["Top: saffron"], ShippingClass.Hazmat)).Value;
        product.AddColor("Original", "#D9A441");
        product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", 9500, null, 0));
        product.AddVariant(new NewVariant("OUD-50", "Original", "50 ml", 12500, 15000, 3));
        product.AddVariant(new NewVariant("OUD-100", "Original", "100 ml", 18500, null, 2));
        return product;
    }
}

internal sealed class FakeCatalogReader : ICatalogReader
{
    public List<ProductView> Products { get; } = [];
    public ProductFilter? LastFilter { get; private set; }

    public Task<IReadOnlyList<DepartmentView>> GetDepartmentsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DepartmentView>>([new DepartmentView(Catalog.Fragrance, [Catalog.Perfume])]);

    public Task<PagedResult<ProductView>> BrowseAsync(ProductFilter filter, CancellationToken cancellationToken)
    {
        LastFilter = filter;
        return Task.FromResult(new PagedResult<ProductView>(Products, filter.Page.Page, filter.Page.PageSize, Products.Count));
    }

    public Task<ProductView?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Product.Slug == slug));
}

internal sealed class InMemoryCatalogStore : IProductRepository, ITaxonomyRepository, ICatalogUnitOfWork
{
    public List<Product> Products { get; } = [];
    public List<Category> Categories { get; } = [Catalog.Perfume];
    public List<Brand> Brands { get; } = [];
    public int Saves { get; private set; }

    public Task<Product?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Slug == slug));

    public Task<Product?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Id == id));

    public Task<Product?> FindByVariantIdAsync(Guid variantId, CancellationToken cancellationToken) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Variants.Any(v => v.Id == variantId)));

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Products.Any(p => p.Slug == slug));

    public void Add(Product product) => Products.Add(product);

    public Task<Category?> FindCategoryAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Categories.FirstOrDefault(c => c.Slug == slug));

    public Task<Brand> GetOrAddBrandAsync(string name, CancellationToken cancellationToken)
    {
        var brand = Brands.FirstOrDefault(b => b.Name == name);
        if (brand is null)
        {
            brand = new Brand(name);
            Brands.Add(brand);
        }

        return Task.FromResult(brand);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.CompletedTask;
    }
}
