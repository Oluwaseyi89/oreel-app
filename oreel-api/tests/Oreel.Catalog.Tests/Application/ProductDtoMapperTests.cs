using Oreel.Catalog.Application;
using Oreel.Catalog.Tests.Domain;

namespace Oreel.Catalog.Tests.Application;

public class ProductDtoMapperTests
{
    [Fact]
    public void Maps_the_shape_the_frontend_renders()
    {
        var product = Catalog.Perfume3Sizes();
        var mapper = new ProductDtoMapper(new FixedClock(DateTimeOffset.UtcNow));

        var dto = mapper.Map(new ProductView(product, "Maison Ora", "perfume", "fragrance"));

        Assert.Equal(product.Slug, dto.Slug);
        Assert.Equal("fragrance", dto.Department);
        Assert.Equal("perfume", dto.Category);
        Assert.Equal(9500, dto.PriceCents);
        Assert.Equal(["30 ml", "50 ml", "100 ml"], dto.Sizes);
        Assert.Equal("Original", Assert.Single(dto.Colors).Name);
        Assert.Equal("Sale", dto.Badge);
        Assert.True(dto.IsHazmat);
        Assert.True(dto.InStock);
    }

    [Fact]
    public void Variants_report_stock_without_exposing_counts()
    {
        var dto = new ProductDtoMapper(new FixedClock(DateTimeOffset.UtcNow))
            .Map(new ProductView(Catalog.Perfume3Sizes(), "Maison Ora", "perfume", "fragrance"));

        var thirty = dto.Variants.Single(v => v.Size == "30 ml");
        var fifty = dto.Variants.Single(v => v.Size == "50 ml");
        Assert.False(thirty.InStock);
        Assert.True(fifty.InStock);
        Assert.Equal(15000, fifty.CompareAtCents);
    }
}
