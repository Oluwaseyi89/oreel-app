using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Tests.Domain;

public class ProductVariantTests
{
    private static ProductVariant Variant(int stock)
    {
        var product = Product.Create(new NewProduct("Slip dress", Guid.CreateVersion7(), Guid.CreateVersion7(), "dress", "d", [], ShippingClass.Standard)).Value;
        product.AddColor("Champagne", "#E8D3B0");
        product.AddVariant(new NewVariant("SLIP-S", "Champagne", "S", 32000, null, stock));
        return product.Variants.Single();
    }

    [Fact]
    public void Available_is_stock_on_hand_less_reserved()
    {
        var variant = Variant(5);

        Assert.True(variant.Reserve(2).IsSuccess);

        Assert.Equal(3, variant.Available);
    }

    [Fact]
    public void Cannot_reserve_more_than_available()
    {
        var variant = Variant(1);

        var result = variant.Reserve(2);

        Assert.Equal("catalog.inventory.insufficient", result.Error.Code);
        Assert.Equal(1, variant.Available);
    }

    [Fact]
    public void Committing_a_reservation_removes_the_stock()
    {
        var variant = Variant(5);
        variant.Reserve(2);

        variant.CommitReservation(2);

        Assert.Equal(3, variant.StockOnHand);
        Assert.Equal(0, variant.Reserved);
    }

    [Fact]
    public void Releasing_a_reservation_returns_it_to_available()
    {
        var variant = Variant(5);
        variant.Reserve(2);

        variant.ReleaseReservation(2);

        Assert.Equal(5, variant.Available);
    }

    [Fact]
    public void Stock_cannot_be_adjusted_below_reserved()
    {
        var variant = Variant(5);
        variant.Reserve(4);

        var result = variant.AdjustStock(-2);

        Assert.Equal("catalog.inventory.below_reserved", result.Error.Code);
    }
}
