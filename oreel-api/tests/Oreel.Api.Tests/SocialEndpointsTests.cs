using System.Net;
using System.Net.Http.Json;

namespace Oreel.Api.Tests;

public class SocialEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Shopper_curates_a_pick_that_others_can_save()
    {
        var admin = await factory.AdminAsync();
        var (dress, _) = await admin.CreateProductAsync("dresses", ("M", 32000, 2));
        var (heels, _) = await admin.CreateProductAsync("shoes", ("38", 41000, 2));
        var curator = await factory.SignedInAsync(displayName: "Zainab Glam");

        var created = await curator.PostAsJsonAsync("/api/v1/picks",
            new { title = "Owambe ready", mood = "Golden hour", productSlugs = new[] { dress, heels } }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var pick = await created.ReadJsonAsync();
        var slug = pick.GetProperty("slug").GetString();
        Assert.Equal("Zainab Glam", pick.GetProperty("curator").GetString());
        Assert.Equal([dress, heels], pick.GetProperty("products").EnumerateArray().Select(p => p.GetProperty("slug").GetString()));

        var fan = await factory.SignedInAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await fan.PutAsync($"/api/v1/picks/{slug}/save", null, Ct)).StatusCode);
        var seen = await (await fan.GetAsync($"/api/v1/picks/{slug}", Ct)).ReadJsonAsync();
        Assert.Equal(1, seen.GetProperty("saves").GetInt32());
        Assert.True(seen.GetProperty("savedByMe").GetBoolean());

        var feed = await (await factory.CreateClient().GetAsync("/api/v1/picks?pageSize=50", Ct)).ReadJsonAsync();
        Assert.Contains(feed.GetProperty("items").EnumerateArray(), p => p.GetProperty("slug").GetString() == slug);
    }

    [Fact]
    public async Task Creating_a_pick_requires_sign_in()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/picks", new { title = "x", mood = "m", productSlugs = new[] { "a" } }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wishlist_add_list_remove()
    {
        var admin = await factory.AdminAsync();
        var (slug, _) = await admin.CreateProductAsync("skincare", ("50 ml", 6500, 4));
        var shopper = await factory.SignedInAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await shopper.PutAsync($"/api/v1/me/wishlist/{slug}", null, Ct)).StatusCode);
        var list = await (await shopper.GetAsync("/api/v1/me/wishlist", Ct)).ReadJsonAsync();
        Assert.Equal(slug, Assert.Single(list.EnumerateArray()).GetProperty("slug").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await shopper.DeleteAsync($"/api/v1/me/wishlist/{slug}", Ct)).StatusCode);
        Assert.Equal(0, (await (await shopper.GetAsync("/api/v1/me/wishlist", Ct)).ReadJsonAsync()).GetArrayLength());
    }
}
