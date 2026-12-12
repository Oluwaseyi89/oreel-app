using Oreel.Orders.Domain;

namespace Oreel.Orders.Tests.Domain;

public class CartTests
{
    private static readonly Guid Dress = Guid.CreateVersion7();
    private static readonly Guid Oud = Guid.CreateVersion7();

    [Fact]
    public void Setting_quantity_adds_updates_and_removes_lines()
    {
        var cart = Cart.Create(ownerId: null);

        cart.SetQuantity(Dress, 2);
        cart.SetQuantity(Dress, 3);
        cart.SetQuantity(Oud, 1);
        cart.SetQuantity(Oud, 0);

        var line = Assert.Single(cart.Lines);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(3, cart.ItemCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Cart.MaxQuantityPerLine + 1)]
    public void Quantity_is_bounded(int quantity)
    {
        var result = Cart.Create(null).SetQuantity(Dress, quantity);

        Assert.Equal("orders.cart.quantity_invalid", result.Error.Code);
    }

    [Fact]
    public void Cart_holds_a_limited_number_of_lines()
    {
        var cart = Cart.Create(null);
        for (var i = 0; i < Cart.MaxLines; i++)
        {
            cart.SetQuantity(Guid.CreateVersion7(), 1);
        }

        Assert.Equal("orders.cart.full", cart.SetQuantity(Guid.CreateVersion7(), 1).Error.Code);
    }

    [Fact]
    public void Merging_a_guest_cart_adds_quantities_within_limits()
    {
        var mine = Cart.Create(Guid.CreateVersion7());
        mine.SetQuantity(Dress, 9);
        var guest = Cart.Create(null);
        guest.SetQuantity(Dress, 5);
        guest.SetQuantity(Oud, 1);

        mine.MergeFrom(guest);

        Assert.Equal(Cart.MaxQuantityPerLine, mine.Lines.Single(l => l.VariantId == Dress).Quantity);
        Assert.Equal(1, mine.Lines.Single(l => l.VariantId == Oud).Quantity);
        Assert.Empty(guest.Lines);
    }

    [Fact]
    public void Owned_carts_are_only_accessible_to_their_owner()
    {
        var owner = Guid.CreateVersion7();
        var cart = Cart.Create(owner);

        Assert.True(cart.IsAccessibleBy(owner));
        Assert.False(cart.IsAccessibleBy(Guid.CreateVersion7()));
        Assert.False(cart.IsAccessibleBy(null));
        Assert.True(Cart.Create(null).IsAccessibleBy(null));
    }
}
