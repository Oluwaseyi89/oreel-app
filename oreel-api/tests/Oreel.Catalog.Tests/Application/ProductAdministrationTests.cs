using Oreel.Catalog.Application;
using Oreel.Catalog.Tests.Domain;

namespace Oreel.Catalog.Tests.Application;

public class ProductAdministrationTests
{
    private readonly InMemoryCatalogStore _store = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static CreateProductCommand NewPerfume(string category = "perfume") =>
        new("Velvet Musk", "Maison Ora", category, "perfume", "Soft musk.", ["Base: musk"], IsHazmat: true);

    [Fact]
    public async Task Creates_a_draft_product_and_its_brand()
    {
        var result = await new CreateProduct(_store, _store, _store).HandleAsync(NewPerfume(), Ct);

        Assert.Equal("velvet-musk", result.Value);
        var product = Assert.Single(_store.Products);
        Assert.Equal(Oreel.Catalog.Domain.ShippingClass.Hazmat, product.ShippingClass);
        Assert.Single(_store.Brands);
        Assert.Equal(1, _store.Saves);
    }

    [Fact]
    public async Task Unknown_category_is_not_found()
    {
        var result = await new CreateProduct(_store, _store, _store).HandleAsync(NewPerfume("candles"), Ct);

        Assert.Equal("catalog.category.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Duplicate_slug_is_a_conflict()
    {
        var handler = new CreateProduct(_store, _store, _store);
        await handler.HandleAsync(NewPerfume(), Ct);

        var result = await handler.HandleAsync(NewPerfume(), Ct);

        Assert.Equal("catalog.product.slug_taken", result.Error.Code);
    }

    [Fact]
    public async Task Colours_and_variants_are_added_then_published()
    {
        await new CreateProduct(_store, _store, _store).HandleAsync(NewPerfume(), Ct);

        Assert.True((await new AddColor(_store, _store).HandleAsync(new AddColorCommand("velvet-musk", "Original", "#EEE"), Ct)).IsSuccess);
        var variant = await new AddVariant(_store, _store).HandleAsync(
            new AddVariantCommand("velvet-musk", "VM-50", "Original", "50 ml", 11000, null, 4), Ct);
        var published = await new PublishProduct(_store, _store, new FixedClock(DateTimeOffset.UtcNow)).HandleAsync("velvet-musk", Ct);

        Assert.True(variant.IsSuccess);
        Assert.True(published.IsSuccess);
        Assert.Equal(Oreel.Catalog.Domain.ProductStatus.Published, _store.Products[0].Status);
    }

    [Fact]
    public async Task Stock_is_adjusted_on_the_variant()
    {
        var product = Catalog.Perfume3Sizes();
        _store.Add(product);
        var variant = product.Variants[0];

        var result = await new AdjustStock(_store, _store).HandleAsync(new AdjustStockCommand(variant.Id, 7), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(7, variant.StockOnHand);
    }

    [Fact]
    public async Task Adjusting_unknown_variant_is_not_found()
    {
        var result = await new AdjustStock(_store, _store).HandleAsync(new AdjustStockCommand(Guid.CreateVersion7(), 1), Ct);

        Assert.Equal("catalog.variant.not_found", result.Error.Code);
    }
}
