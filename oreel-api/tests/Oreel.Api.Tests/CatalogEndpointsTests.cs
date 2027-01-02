using System.Net;
using System.Net.Http.Json;

namespace Oreel.Api.Tests;

public class CatalogEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Departments_carry_the_vocabulary_the_web_app_uses()
    {
        var departments = await (await factory.CreateClient().GetAsync("/api/v1/catalog/departments", Ct)).ReadJsonAsync();

        Assert.Equal(4, departments.GetArrayLength());
        var fragrance = departments.EnumerateArray().Single(d => d.GetProperty("slug").GetString() == "fragrance");
        Assert.Equal("Volume", fragrance.GetProperty("sizeLabel").GetString());
        Assert.Equal("Edition", fragrance.GetProperty("colorLabel").GetString());
        Assert.Equal(2, fragrance.GetProperty("categories").GetArrayLength());
    }

    [Fact]
    public async Task Unknown_sort_is_a_400()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/catalog/products?sort=cheapest", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("catalog.query.sort_invalid", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Admin_creates_a_product_that_shoppers_can_browse()
    {
        var admin = await factory.AdminAsync();
        var (slug, _) = await admin.CreateProductAsync("perfume", ("30 ml", 9500, 3), ("100 ml", 18500, 1));

        var product = await (await factory.CreateClient().GetAsync($"/api/v1/catalog/products/{slug}", Ct)).ReadJsonAsync();
        Assert.Equal(9500, product.GetProperty("priceCents").GetInt64());
        Assert.Equal("fragrance", product.GetProperty("department").GetString());
        Assert.True(product.GetProperty("isHazmat").GetBoolean());
        Assert.Equal(2, product.GetProperty("variants").GetArrayLength());

        var page = await (await factory.CreateClient().GetAsync($"/api/v1/catalog/products?q={slug.Split('-').Last()}&department=fragrance", Ct)).ReadJsonAsync();
        Assert.Contains(page.GetProperty("items").EnumerateArray(), p => p.GetProperty("slug").GetString() == slug);
        Assert.True(page.GetProperty("totalCount").GetInt32() >= 1);
    }

    [Fact]
    public async Task Admin_can_restock_a_variant()
    {
        var admin = await factory.AdminAsync();
        var (slug, variants) = await admin.CreateProductAsync("makeup", ("One size", 2500, 0));

        var response = await admin.PostAsJsonAsync($"/api/v1/admin/catalog/variants/{variants["One size"]}/stock", new { delta = 5 }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var product = await (await factory.CreateClient().GetAsync($"/api/v1/catalog/products/{slug}", Ct)).ReadJsonAsync();
        Assert.True(product.GetProperty("inStock").GetBoolean());
    }

    [Fact]
    public async Task Catalog_administration_requires_the_admin_role()
    {
        var shopper = await factory.SignedInAsync();
        var body = new { name = "Nope", brand = "B", category = "perfume", silhouette = "perfume", description = "d", details = Array.Empty<string>() };

        Assert.Equal(HttpStatusCode.Forbidden, (await shopper.PostAsJsonAsync("/api/v1/admin/catalog/products", body, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync("/api/v1/admin/catalog/products", body, Ct)).StatusCode);
    }
}
