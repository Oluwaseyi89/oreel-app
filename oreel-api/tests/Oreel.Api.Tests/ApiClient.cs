using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Oreel.Api.Tests;

/// <summary>Small helpers so tests read like the web app's calls.</summary>
internal static class ApiClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(string.IsNullOrEmpty(body) ? "null" : body).RootElement.Clone();
    }

    public static string ProblemCode(this JsonElement problem) => problem.GetProperty("code").GetString()!;

    /// <remarks>
    /// Display names default to unique values: two simultaneous sign-ups with the same name race for
    /// the same handle, and the loser correctly gets a retryable 409.
    /// </remarks>
    public static async Task<HttpClient> SignedInAsync(this OreelApiFactory factory, string? email = null, string? displayName = null)
    {
        displayName ??= $"Shopper {Guid.NewGuid():N}"[..16];
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = email ?? $"shopper-{Guid.NewGuid():N}@oreel.test", password = "s3cret-pass", displayName });
        if (!response.IsSuccessStatusCode)
        {
            response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "s3cret-pass" });
        }

        var session = await response.ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        return client;
    }

    public static Task<HttpClient> AdminAsync(this OreelApiFactory factory) =>
        factory.SignedInAsync(OreelApiFactory.AdminEmail, "Oreel Admin");

    /// <summary>Creates and publishes a product through the admin API; returns its slug and variant ids by size.</summary>
    public static async Task<(string Slug, Dictionary<string, Guid> Variants)> CreateProductAsync(
        this HttpClient admin, string category, params (string Size, long PriceCents, int Stock)[] variants)
    {
        var name = $"Test product {Guid.NewGuid():N}"[..24];
        var created = await (await admin.PostAsJsonAsync("/api/admin/catalog/products", new
        {
            name,
            brand = "Maison Test",
            category,
            silhouette = "perfume",
            description = "A test product.",
            details = new[] { "Detail one" },
            isHazmat = category is "perfume" or "body-mists",
        })).ReadJsonAsync();
        var slug = created.GetProperty("slug").GetString()!;

        (await admin.PostAsJsonAsync($"/api/admin/catalog/products/{slug}/colors", new { name = "Original", hex = "#D9A441" })).EnsureSuccessStatusCode();
        var ids = new Dictionary<string, Guid>();
        foreach (var (size, price, stock) in variants)
        {
            var variant = await (await admin.PostAsJsonAsync($"/api/admin/catalog/products/{slug}/variants", new
            {
                sku = $"{slug}-{size}".Replace(" ", string.Empty).ToUpperInvariant(),
                color = "Original",
                size,
                priceCents = price,
                stock,
            })).ReadJsonAsync();
            ids[size] = variant.GetProperty("id").GetGuid();
        }

        (await admin.PostAsync($"/api/admin/catalog/products/{slug}/publish", null)).EnsureSuccessStatusCode();
        return (slug, ids);
    }
}
