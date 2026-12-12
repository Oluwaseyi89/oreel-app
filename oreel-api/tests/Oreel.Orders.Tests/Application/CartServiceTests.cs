namespace Oreel.Orders.Tests.Application;

public class CartServiceTests
{
    private readonly OrdersHarness _h = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Guest_cart_is_priced_from_the_catalog_with_shipping()
    {
        var dress = _h.Catalog.Add(32000);
        var cart = await _h.Carts.CreateAsync(null, Ct);

        var view = (await _h.Carts.SetLineAsync(cart.Id, null, dress.VariantId, 1, Ct)).Value;

        var line = Assert.Single(view.Lines);
        Assert.Equal(32000, line.UnitPriceCents);
        Assert.Equal(32000, view.SubtotalCents);
        Assert.Equal(1500, view.ShippingCents);
        Assert.Equal(33500, view.TotalCents);
        Assert.Equal(18000, view.FreeShippingRemainingCents);
    }

    [Fact]
    public async Task Shipping_is_free_from_the_threshold()
    {
        var dress = _h.Catalog.Add(25000);
        var cart = await _h.Carts.CreateAsync(null, Ct);

        var view = (await _h.Carts.SetLineAsync(cart.Id, null, dress.VariantId, 2, Ct)).Value;

        Assert.Equal(0, view.ShippingCents);
        Assert.Equal(0, view.FreeShippingRemainingCents);
    }

    [Fact]
    public async Task Unknown_or_unpublished_variants_cannot_be_added()
    {
        var hidden = _h.Catalog.Add(1000, purchasable: false);
        var cart = await _h.Carts.CreateAsync(null, Ct);

        Assert.Equal("orders.cart.item_unavailable", (await _h.Carts.SetLineAsync(cart.Id, null, hidden.VariantId, 1, Ct)).Error.Code);
        Assert.Equal("orders.cart.item_unavailable", (await _h.Carts.SetLineAsync(cart.Id, null, Guid.CreateVersion7(), 1, Ct)).Error.Code);
    }

    [Fact]
    public async Task Someone_elses_cart_is_not_found()
    {
        var cart = await _h.Carts.CreateAsync(Guid.CreateVersion7(), Ct);

        var result = await _h.Carts.GetAsync(cart.Id, Guid.CreateVersion7(), Ct);

        Assert.Equal("orders.cart.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Claiming_merges_a_guest_cart_into_the_shoppers_cart()
    {
        var me = Guid.CreateVersion7();
        var dress = _h.Catalog.Add(32000);
        var oud = _h.Catalog.Add(18500, hazmat: true);
        var mine = await _h.Carts.MineAsync(me, Ct);
        await _h.Carts.SetLineAsync(mine.Id, me, dress.VariantId, 1, Ct);
        var guest = await _h.Carts.CreateAsync(null, Ct);
        await _h.Carts.SetLineAsync(guest.Id, null, dress.VariantId, 2, Ct);
        await _h.Carts.SetLineAsync(guest.Id, null, oud.VariantId, 1, Ct);

        var merged = (await _h.Carts.ClaimAsync(guest.Id, me, Ct)).Value;

        Assert.Equal(mine.Id, merged.Id);
        Assert.Equal(3, merged.Lines.Single(l => l.VariantId == dress.VariantId).Quantity);
        Assert.Equal(4, merged.ItemCount);
        Assert.DoesNotContain(_h.Store.Carts, c => c.Id == guest.Id);
    }

    [Fact]
    public async Task Claiming_a_guest_cart_without_an_existing_cart_takes_ownership()
    {
        var me = Guid.CreateVersion7();
        var guest = await _h.Carts.CreateAsync(null, Ct);

        var claimed = (await _h.Carts.ClaimAsync(guest.Id, me, Ct)).Value;

        Assert.Equal(guest.Id, claimed.Id);
        Assert.Equal("orders.cart.not_found", (await _h.Carts.GetAsync(guest.Id, null, Ct)).Error.Code);
    }
}
