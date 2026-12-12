using Oreel.Social.Application;

namespace Oreel.Social.Tests;

public class WishlistTests
{
    private readonly InMemorySocialStore _store = new();
    private readonly FakeCatalog _catalog = new();
    private readonly Guid _me = Guid.CreateVersion7();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Wishlist Wishlist => new(_store, _store, _catalog);

    [Fact]
    public async Task Adding_twice_keeps_one_entry()
    {
        _catalog.Add("oud-rose");

        await Wishlist.AddAsync(_me, "oud-rose", Ct);
        await Wishlist.AddAsync(_me, "oud-rose", Ct);

        var items = await Wishlist.ListAsync(_me, Ct);
        Assert.Equal("oud-rose", Assert.Single(items).Slug);
    }

    [Fact]
    public async Task Removing_is_idempotent()
    {
        _catalog.Add("oud-rose");
        await Wishlist.AddAsync(_me, "oud-rose", Ct);

        Assert.True((await Wishlist.RemoveAsync(_me, "oud-rose", Ct)).IsSuccess);
        Assert.True((await Wishlist.RemoveAsync(_me, "oud-rose", Ct)).IsSuccess);
        Assert.Empty(await Wishlist.ListAsync(_me, Ct));
    }

    [Fact]
    public async Task Unknown_product_is_not_found()
    {
        var result = await Wishlist.AddAsync(_me, "ghost", Ct);

        Assert.Equal("social.product.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Wishlists_are_private_to_each_shopper()
    {
        _catalog.Add("oud-rose");
        await Wishlist.AddAsync(_me, "oud-rose", Ct);

        Assert.Empty(await Wishlist.ListAsync(Guid.CreateVersion7(), Ct));
    }
}
