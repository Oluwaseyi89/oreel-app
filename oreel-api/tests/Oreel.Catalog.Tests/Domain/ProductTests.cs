using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Tests.Domain;

public class ProductTests
{
    private static readonly Guid Brand = Guid.CreateVersion7();
    private static readonly Guid Category = Guid.CreateVersion7();
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private static Product NewPerfume() =>
        Product.Create(new NewProduct(
            Name: "Oud Rose eau de parfum",
            BrandId: Brand,
            CategoryId: Category,
            Silhouette: "perfume",
            Description: "Smoky rose over oud.",
            Details: ["Top: saffron", "Heart: rose", "Base: oud"],
            ShippingClass: ShippingClass.Hazmat)).Value;

    [Fact]
    public void Create_derives_slug_from_name()
    {
        Assert.Equal("oud-rose-eau-de-parfum", NewPerfume().Slug);
    }

    [Fact]
    public void Create_rejects_blank_name()
    {
        var result = Product.Create(new NewProduct("  ", Brand, Category, "dress", "d", [], ShippingClass.Standard));

        Assert.Equal("catalog.product.name_required", result.Error.Code);
    }

    [Fact]
    public void Create_rejects_invalid_explicit_slug()
    {
        var result = Product.Create(new NewProduct("Dress", Brand, Category, "dress", "d", [], ShippingClass.Standard, Slug: "Not A Slug"));

        Assert.Equal("catalog.product.slug_invalid", result.Error.Code);
    }

    [Fact]
    public void Variants_carry_their_own_price_and_from_price_is_the_cheapest()
    {
        var product = NewPerfume();
        product.AddColor("Original", "#D9A441");

        Assert.True(product.AddVariant(new NewVariant("OUD-100", "Original", "100 ml", 18500, null, 5)).IsSuccess);
        Assert.True(product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", 9500, null, 5)).IsSuccess);

        Assert.Equal(9500, product.FromPriceCents);
        Assert.Equal(["30 ml", "100 ml"], product.Sizes);
    }

    [Fact]
    public void Variant_requires_a_known_colour()
    {
        var product = NewPerfume();

        var result = product.AddVariant(new NewVariant("OUD-30", "Noir", "30 ml", 9500, null, 1));

        Assert.Equal("catalog.variant.color_unknown", result.Error.Code);
    }

    [Fact]
    public void Variant_sku_must_be_unique_within_product()
    {
        var product = NewPerfume();
        product.AddColor("Original", "#D9A441");
        product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", 9500, null, 1));

        var result = product.AddVariant(new NewVariant("OUD-30", "Original", "50 ml", 12500, null, 1));

        Assert.Equal("catalog.variant.sku_duplicate", result.Error.Code);
    }

    [Fact]
    public void Same_colour_and_size_cannot_be_added_twice()
    {
        var product = NewPerfume();
        product.AddColor("Original", "#D9A441");
        product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", 9500, null, 1));

        var result = product.AddVariant(new NewVariant("OUD-30B", "Original", "30 ml", 9500, null, 1));

        Assert.Equal("catalog.variant.option_duplicate", result.Error.Code);
    }

    [Theory]
    [InlineData(0, null, "catalog.variant.price_invalid")]
    [InlineData(9500, 9000L, "catalog.variant.compare_at_invalid")]
    public void Variant_prices_are_validated(long price, long? compareAt, string code)
    {
        var product = NewPerfume();
        product.AddColor("Original", "#D9A441");

        var result = product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", price, compareAt, 1));

        Assert.Equal(code, result.Error.Code);
    }

    [Fact]
    public void Cannot_publish_without_variants()
    {
        var result = NewPerfume().Publish(new FixedClock(Now));

        Assert.Equal("catalog.product.no_variants", result.Error.Code);
    }

    [Fact]
    public void Publishing_stamps_the_publish_time()
    {
        var product = NewPerfume();
        product.AddColor("Original", "#D9A441");
        product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", 9500, null, 1));

        product.Publish(new FixedClock(Now));

        Assert.Equal(ProductStatus.Published, product.Status);
        Assert.Equal(Now, product.PublishedAt);
    }

    [Fact]
    public void Badge_prefers_sale_then_limited_then_new()
    {
        var clock = new FixedClock(Now);
        var product = NewPerfume();
        product.AddColor("Original", "#D9A441");
        product.AddVariant(new NewVariant("OUD-30", "Original", "30 ml", 9500, null, 1));
        product.Publish(clock);

        Assert.Equal(ProductBadge.New, product.BadgeAt(Now.AddDays(10)));
        Assert.Null(product.BadgeAt(Now.AddDays(Product.NewForDays + 1)));

        product.MarkLimited(true);
        Assert.Equal(ProductBadge.Limited, product.BadgeAt(Now.AddDays(10)));

        product.AddVariant(new NewVariant("OUD-50", "Original", "50 ml", 9000, 12500, 1));
        Assert.Equal(ProductBadge.Sale, product.BadgeAt(Now.AddDays(10)));
    }

    [Fact]
    public void Reviews_update_average_rating()
    {
        var product = NewPerfume();

        product.ApplyReview(5);
        product.ApplyReview(4);
        product.ApplyReview(4);

        Assert.Equal(3, product.ReviewCount);
        Assert.Equal(4.3m, product.Rating);
    }

    [Fact]
    public void Rating_is_zero_without_reviews()
    {
        Assert.Equal(0m, NewPerfume().Rating);
    }
}
