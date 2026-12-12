using Oreel.Social.Domain;

namespace Oreel.Social.Tests;

public class PickTests
{
    private static readonly Curator Ada = new(Guid.CreateVersion7(), "Ada Obi", "ada-obi");

    private static List<Guid> Products(int count) => Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7()).ToList();

    [Fact]
    public void Creating_a_pick_keeps_product_order()
    {
        var products = Products(3);

        var pick = Pick.Create("Lagos wedding guest", "lagos-wedding-guest", Ada, "Golden hour", products).Value;

        Assert.Equal(products, pick.ProductIds);
        Assert.Equal("ada-obi", pick.Curator.Handle);
        Assert.Equal(0, pick.SaveCount);
    }

    [Fact]
    public void Pick_needs_a_title()
    {
        Assert.Equal("social.pick.title_required", Pick.Create(" ", "x", Ada, "m", Products(1)).Error.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Pick.MaxProducts + 1)]
    public void Pick_holds_between_one_and_max_products(int count)
    {
        Assert.Equal("social.pick.product_count", Pick.Create("T", "t", Ada, "m", Products(count)).Error.Code);
    }

    [Fact]
    public void Duplicate_products_are_collapsed()
    {
        var id = Guid.CreateVersion7();

        var pick = Pick.Create("T", "t", Ada, "m", [id, id]).Value;

        Assert.Single(pick.ProductIds);
    }

    [Fact]
    public void Save_count_never_goes_negative()
    {
        var pick = Pick.Create("T", "t", Ada, "m", Products(1)).Value;

        pick.RecordSave();
        pick.RecordUnsave();
        pick.RecordUnsave();

        Assert.Equal(0, pick.SaveCount);
    }
}
