using Oreel.Social.Application;
using Oreel.Social.Domain;

namespace Oreel.Social.Tests;

public class PicksUseCaseTests
{
    private readonly InMemorySocialStore _store = new();
    private readonly FakeCatalog _catalog = new();
    private static readonly Curator Ada = new(Guid.CreateVersion7(), "Ada Obi", "ada-obi");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private PickQueries Queries => new(_store, _store, _catalog);

    private async Task<PickDto> CreateAsync(string title = "Lagos wedding guest", params string[] slugs)
    {
        if (slugs.Length == 0)
        {
            slugs = ["slip-dress", "gold-heels"];
        }

        foreach (var slug in slugs.Where(s => _catalog.Products.All(p => p.Slug != s)))
        {
            _catalog.Add(slug);
        }

        return (await new CreatePick(_store, _store, _catalog, Queries).HandleAsync(Ada, new CreatePickCommand(title, "Golden hour", slugs), Ct)).Value;
    }

    [Fact]
    public async Task Created_pick_lists_its_products_in_order()
    {
        var pick = await CreateAsync();

        Assert.Equal("lagos-wedding-guest", pick.Slug);
        Assert.Equal(["slip-dress", "gold-heels"], pick.Products.Select(p => p.Slug));
        Assert.Equal("@ada-obi", pick.CuratorHandle);
    }

    [Fact]
    public async Task Unknown_products_are_rejected()
    {
        var result = await new CreatePick(_store, _store, _catalog, Queries)
            .HandleAsync(Ada, new CreatePickCommand("T", "m", ["not-in-catalog"]), Ct);

        Assert.Equal("social.pick.product_unknown", result.Error.Code);
    }

    [Fact]
    public async Task Titles_that_collide_get_unique_slugs()
    {
        await CreateAsync();

        var second = await CreateAsync();

        Assert.NotEqual("lagos-wedding-guest", second.Slug);
        Assert.StartsWith("lagos-wedding-guest-", second.Slug);
    }

    [Fact]
    public async Task Saving_is_idempotent_and_reflected_for_the_saver()
    {
        var pick = await CreateAsync();
        var me = Guid.CreateVersion7();
        var save = new SavePick(_store, _store);

        await save.SaveAsync(pick.Slug, me, Ct);
        await save.SaveAsync(pick.Slug, me, Ct);

        var mine = (await Queries.GetAsync(pick.Slug, me, Ct)).Value;
        Assert.Equal(1, mine.Saves);
        Assert.True(mine.SavedByMe);
        Assert.False((await Queries.GetAsync(pick.Slug, null, Ct)).Value.SavedByMe);

        await save.UnsaveAsync(pick.Slug, me, Ct);
        await save.UnsaveAsync(pick.Slug, me, Ct);
        Assert.Equal(0, (await Queries.GetAsync(pick.Slug, me, Ct)).Value.Saves);
    }

    [Fact]
    public async Task Saving_unknown_pick_is_not_found()
    {
        var result = await new SavePick(_store, _store).SaveAsync("missing", Guid.CreateVersion7(), Ct);

        Assert.Equal("social.pick.not_found", result.Error.Code);
    }

    [Fact]
    public async Task Feed_is_paged_with_most_saved_first()
    {
        var quiet = await CreateAsync("Quiet");
        var popular = await CreateAsync("Popular");
        await new SavePick(_store, _store).SaveAsync(popular.Slug, Guid.CreateVersion7(), Ct);

        var page = await Queries.ListAsync(Oreel.Common.Paging.PageRequest.Create(1, 1), null, Ct);

        Assert.Equal(popular.Slug, Assert.Single(page.Items).Slug);
        Assert.Equal(2, page.TotalCount);
        Assert.NotEqual(quiet.Slug, page.Items[0].Slug);
    }
}
