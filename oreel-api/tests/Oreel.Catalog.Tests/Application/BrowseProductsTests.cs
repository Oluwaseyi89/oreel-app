using Oreel.Catalog.Application;
using Oreel.Catalog.Tests.Domain;
using Oreel.Common.Paging;

namespace Oreel.Catalog.Tests.Application;

public class BrowseProductsTests
{
    private readonly FakeCatalogReader _reader = new();
    private readonly FixedClock _clock = new(DateTimeOffset.UtcNow);

    private BrowseProducts Handler() => new(_reader, new ProductDtoMapper(_clock));

    [Fact]
    public async Task Unknown_sort_is_a_validation_error()
    {
        var result = await Handler().HandleAsync(new ProductListQuery(Sort: "cheapest"), TestContext.Current.CancellationToken);

        Assert.Equal("catalog.query.sort_invalid", result.Error.Code);
    }

    [Theory]
    [InlineData(null, ProductSort.Recommended)]
    [InlineData("newest", ProductSort.Newest)]
    [InlineData("price-asc", ProductSort.PriceAsc)]
    [InlineData("price-desc", ProductSort.PriceDesc)]
    [InlineData("rating", ProductSort.Rating)]
    public async Task Sort_keys_match_the_frontend(string? key, ProductSort expected)
    {
        await Handler().HandleAsync(new ProductListQuery(Sort: key), TestContext.Current.CancellationToken);

        Assert.Equal(expected, _reader.LastFilter!.Sort);
    }

    [Fact]
    public async Task Filters_are_trimmed_and_paging_is_clamped()
    {
        await Handler().HandleAsync(new ProductListQuery(Q: "  oud ", Department: "fragrance", PageSize: 1000), TestContext.Current.CancellationToken);

        Assert.Equal("oud", _reader.LastFilter!.Search);
        Assert.Equal("fragrance", _reader.LastFilter.Department);
        Assert.Equal(PageRequest.MaxPageSize, _reader.LastFilter.Page.PageSize);
    }

    [Fact]
    public async Task Results_are_mapped_to_product_dtos()
    {
        _reader.Products.Add(new ProductView(Catalog.Perfume3Sizes(), "Maison Ora", "perfume", "fragrance"));

        var result = await Handler().HandleAsync(new ProductListQuery(), TestContext.Current.CancellationToken);

        var dto = Assert.Single(result.Value.Items);
        Assert.Equal("Maison Ora", dto.Brand);
        Assert.Equal(1, result.Value.TotalCount);
    }
}
