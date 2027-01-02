using Microsoft.Extensions.DependencyInjection;
using Oreel.Api.Seeding;

namespace Oreel.Api.Tests;

public class DemoCatalogSeederTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<DemoSeedResult> SeedAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DemoCatalogSeeder>().SeedAsync(Ct);
    }

    [Fact]
    public async Task Seeds_the_web_apps_catalog_and_picks_once()
    {
        await SeedAsync();
        var second = await SeedAsync();

        Assert.Equal(0, second.ProductsCreated);
        Assert.Equal(0, second.PicksCreated);

        var client = factory.CreateClient();
        var dress = await (await client.GetAsync("/api/v1/catalog/products/satin-slip-dress", Ct)).ReadJsonAsync();
        Assert.Equal("Maison Arlo", dress.GetProperty("brand").GetString());
        Assert.Equal(3 * 5, dress.GetProperty("variants").GetArrayLength());

        var perfume = await (await client.GetAsync("/api/v1/catalog/products/oud-rose-parfum", Ct)).ReadJsonAsync();
        var prices = perfume.GetProperty("variants").EnumerateArray().Select(v => v.GetProperty("priceCents").GetInt64()).Distinct().Count();
        Assert.True(prices > 1, "volume-specific prices are seeded");

        var pick = await (await client.GetAsync("/api/v1/picks/date-night-glam", Ct)).ReadJsonAsync();
        Assert.Equal("zainab.glam", pick.GetProperty("curatorHandle").GetString());
        Assert.Equal(4, pick.GetProperty("products").GetArrayLength());
    }
}
