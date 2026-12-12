using Oreel.Catalog.Application;
using Oreel.Catalog.Tests.Domain;

namespace Oreel.Catalog.Tests.Application;

public class GetProductTests
{
    [Fact]
    public async Task Missing_product_is_not_found()
    {
        var handler = new GetProduct(new FakeCatalogReader(), new ProductDtoMapper(new FixedClock(DateTimeOffset.UtcNow)));

        var result = await handler.HandleAsync("nope", TestContext.Current.CancellationToken);

        Assert.Equal("catalog.product.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Departments_include_their_categories_and_vocabulary()
    {
        var handler = new ListDepartments(new FakeCatalogReader());

        var departments = await handler.HandleAsync(TestContext.Current.CancellationToken);

        var fragrance = Assert.Single(departments);
        Assert.Equal("Volume", fragrance.SizeLabel);
        Assert.Equal("Edition", fragrance.ColorLabel);
        Assert.Equal(30, fragrance.ReturnWindowDays);
        Assert.Equal("perfume", Assert.Single(fragrance.Categories).Slug);
    }
}
