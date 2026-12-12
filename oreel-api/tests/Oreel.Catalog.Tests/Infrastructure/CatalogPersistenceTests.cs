using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Catalog.Application;
using Oreel.Catalog.Contracts;
using Oreel.Catalog.Domain;
using Oreel.Catalog.Infrastructure;
using Oreel.Common.Paging;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Tests.Infrastructure;

public class CatalogPersistenceTests(CatalogDatabaseFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Creates and publishes a product with one variant per (colour, size, price, stock).</summary>
    private async Task<Product> SeedProductAsync(string name, string category, params (string Size, long Price, int Stock)[] variants)
    {
        await using var scope = fixture.CreateScope();
        var create = scope.ServiceProvider.GetRequiredService<CreateProduct>();
        var slug = (await create.HandleAsync(new CreateProductCommand(name, "Maison Test", category, "perfume", "d", ["x"]), Ct)).Value;

        var products = scope.ServiceProvider.GetRequiredService<IProductRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICatalogUnitOfWork>();
        var product = (await products.FindBySlugAsync(slug, Ct))!;
        product.AddColor("Original", "#D9A441");
        foreach (var (size, price, stock) in variants)
        {
            product.AddVariant(new NewVariant($"{slug}-{size}".ToUpperInvariant(), "Original", size, price, null, stock));
        }

        product.Publish(new SystemClock());
        await unitOfWork.SaveChangesAsync(Ct);
        return product;
    }

    private static string Unique(string name) => $"{name} {Guid.NewGuid().ToString("N")[..8]}";

    [Fact]
    public async Task Migrations_cover_the_whole_model()
    {
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Ct));
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Reference_departments_and_categories_are_seeded_by_migration()
    {
        await using var scope = fixture.CreateScope();
        var departments = await scope.ServiceProvider.GetRequiredService<ListDepartments>().HandleAsync(Ct);

        Assert.Equal(["fashion", "hair", "beauty", "fragrance"], departments.Select(d => d.Slug));
        Assert.Equal(14, departments.Sum(d => d.Categories.Count));
        Assert.Equal("Shade", departments.Single(d => d.Slug == "beauty").ColorLabel);
        Assert.Equal("Length", departments.Single(d => d.Slug == "hair").SizeLabel);
    }

    [Fact]
    public async Task Products_round_trip_with_variants_colours_and_details()
    {
        var saved = await SeedProductAsync(Unique("Round Trip"), "perfume", ("30 ml", 9500, 2), ("100 ml", 18500, 1));

        await using var scope = fixture.CreateScope();
        var dto = (await scope.ServiceProvider.GetRequiredService<GetProduct>().HandleAsync(saved.Slug, Ct)).Value;

        Assert.Equal("fragrance", dto.Department);
        Assert.Equal("Maison Test", dto.Brand);
        Assert.Equal(9500, dto.PriceCents);
        Assert.Equal(["30 ml", "100 ml"], dto.Sizes);
        Assert.Equal(["x"], dto.Details);
        Assert.Equal("New", dto.Badge);
    }

    [Fact]
    public async Task Browse_filters_by_department_category_and_search_then_sorts_by_price()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        await SeedProductAsync($"Pricey {tag}", "perfume", ("100 ml", 30000, 1));
        await SeedProductAsync($"Cheap {tag}", "body-mists", ("100 ml", 4000, 1));
        await SeedProductAsync($"Lipstick {tag}", "makeup", ("One size", 2500, 1));

        await using var scope = fixture.CreateScope();
        var browse = scope.ServiceProvider.GetRequiredService<BrowseProducts>();

        var fragrance = (await browse.HandleAsync(new ProductListQuery(Q: tag, Department: "fragrance", Sort: "price-asc"), Ct)).Value;
        Assert.Equal([$"Cheap {tag}", $"Pricey {tag}"], fragrance.Items.Select(p => p.Name));

        var mists = (await browse.HandleAsync(new ProductListQuery(Q: tag, Category: "body-mists"), Ct)).Value;
        Assert.Equal($"Cheap {tag}", Assert.Single(mists.Items).Name);

        var byBrand = (await browse.HandleAsync(new ProductListQuery(Q: "maison test", PageSize: 1), Ct)).Value;
        Assert.True(byBrand.TotalCount >= 3);
        Assert.Single(byBrand.Items);
    }

    [Fact]
    public async Task Search_treats_wildcards_literally()
    {
        await using var scope = fixture.CreateScope();
        var result = (await scope.ServiceProvider.GetRequiredService<BrowseProducts>()
            .HandleAsync(new ProductListQuery(Q: "%"), Ct)).Value;

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Draft_products_are_hidden_from_browsing()
    {
        await using var scope = fixture.CreateScope();
        var slug = (await scope.ServiceProvider.GetRequiredService<CreateProduct>()
            .HandleAsync(new CreateProductCommand(Unique("Draft"), "Maison Test", "perfume", "perfume", "d", []), Ct)).Value;

        var result = await scope.ServiceProvider.GetRequiredService<GetProduct>().HandleAsync(slug, Ct);

        Assert.Equal("catalog.product.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Lookup_returns_variant_snapshots_for_other_modules()
    {
        var product = await SeedProductAsync(Unique("Lookup"), "wigs", ("18\"", 42000, 3));
        var variantId = product.Variants.Single().Id;

        await using var scope = fixture.CreateScope();
        var snapshot = Assert.Single(await scope.ServiceProvider.GetRequiredService<ICatalogLookup>().GetVariantsAsync([variantId], Ct));

        Assert.Equal("hair", snapshot.Department);
        Assert.Equal(14, snapshot.ReturnWindowDays);
        Assert.Equal(42000, snapshot.PriceCents);
        Assert.Equal(3, snapshot.Available);
        Assert.True(snapshot.IsPurchasable);
    }

    [Fact]
    public async Task Reservation_is_all_or_nothing_and_idempotent()
    {
        var product = await SeedProductAsync(Unique("Stock"), "perfume", ("30 ml", 9500, 2), ("50 ml", 12500, 1));
        var thirty = product.Variants.Single(v => v.Size == "30 ml").Id;
        var fifty = product.Variants.Single(v => v.Size == "50 ml").Id;

        await using var scope = fixture.CreateScope();
        var inventory = scope.ServiceProvider.GetRequiredService<IInventory>();
        var lookup = scope.ServiceProvider.GetRequiredService<ICatalogLookup>();

        var tooMany = await inventory.ReserveAsync(Guid.CreateVersion7(), [new(thirty, 1), new(fifty, 2)], Ct);
        Assert.Equal("catalog.inventory.insufficient", tooMany.Error.Code);
        Assert.Equal(2, (await lookup.GetVariantsAsync([thirty], Ct)).Single().Available);

        var order = Guid.CreateVersion7();
        Assert.True((await inventory.ReserveAsync(order, [new(thirty, 2)], Ct)).IsSuccess);
        Assert.True((await inventory.ReserveAsync(order, [new(thirty, 2)], Ct)).IsSuccess);
        Assert.Equal(0, (await lookup.GetVariantsAsync([thirty], Ct)).Single().Available);

        await inventory.ReleaseAsync(order, Ct);
        await inventory.ReleaseAsync(order, Ct);
        Assert.Equal(2, (await lookup.GetVariantsAsync([thirty], Ct)).Single().Available);
    }

    [Fact]
    public async Task Committed_reservation_removes_stock_on_hand()
    {
        var product = await SeedProductAsync(Unique("Commit"), "perfume", ("30 ml", 9500, 5));
        var variant = product.Variants.Single().Id;
        var order = Guid.CreateVersion7();

        await using (var scope = fixture.CreateScope())
        {
            var inventory = scope.ServiceProvider.GetRequiredService<IInventory>();
            await inventory.ReserveAsync(order, [new(variant, 2)], Ct);
            await inventory.CommitAsync(order, Ct);
            await inventory.CommitAsync(order, Ct);
        }

        await using var check = fixture.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var stored = await db.Set<ProductVariant>().AsNoTracking().SingleAsync(v => v.Id == variant, Ct);
        Assert.Equal(3, stored.StockOnHand);
        Assert.Equal(0, stored.Reserved);
    }

    [Fact]
    public async Task Concurrent_reservations_never_oversell()
    {
        var product = await SeedProductAsync(Unique("Race"), "perfume", ("30 ml", 9500, 3));
        var variant = product.Variants.Single().Id;

        var attempts = Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var scope = fixture.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IInventory>()
                .ReserveAsync(Guid.CreateVersion7(), [new(variant, 1)], Ct);
        });

        var results = await Task.WhenAll(attempts);

        Assert.Equal(3, results.Count(r => r.IsSuccess));
    }

    [Fact]
    public async Task Lookup_finds_published_product_summaries_by_id_and_slug()
    {
        var product = await SeedProductAsync(Unique("Summary"), "skincare", ("50 ml", 6500, 1));

        await using var scope = fixture.CreateScope();
        var lookup = scope.ServiceProvider.GetRequiredService<ICatalogLookup>();

        var byId = Assert.Single(await lookup.GetProductsAsync([product.Id], Ct));
        Assert.Equal(product.Slug, byId.Slug);
        Assert.Equal(6500, byId.FromPriceCents);
        Assert.Equal("Maison Test", (await lookup.FindProductAsync(product.Slug, Ct))!.Brand);
        Assert.Null(await lookup.FindProductAsync("no-such-product", Ct));
    }

    [Fact]
    public async Task Concurrent_products_can_introduce_the_same_new_brand()
    {
        var brand = $"Brand {Guid.NewGuid():N}";

        var creations = Enumerable.Range(0, 4).Select(async i =>
        {
            await using var scope = fixture.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<CreateProduct>()
                .HandleAsync(new CreateProductCommand(Unique($"Brand race {i}"), brand, "perfume", "perfume", "d", []), Ct);
        });

        var results = await Task.WhenAll(creations);

        Assert.All(results, r => Assert.True(r.IsSuccess));
        await using var check = fixture.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<CatalogDbContext>();
        Assert.Equal(1, await db.Brands.CountAsync(b => b.Name == brand, Ct));
    }
}
