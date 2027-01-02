using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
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

    /// <summary>
    /// A client that behaves like the web app in a browser: HTTPS (so Secure cookies flow), a cookie jar
    /// for the HttpOnly session cookies, and the CSRF header the app sends on every request.
    /// </summary>
    public static HttpClient BrowserClient(this WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        client.DefaultRequestHeaders.Add("X-Oreel-Csrf", "1");
        return client;
    }

    /// <remarks>
    /// Display names default to unique values: two simultaneous sign-ups with the same name race for
    /// the same handle, and the loser correctly gets a retryable 409.
    /// </remarks>
    public static async Task<HttpClient> SignedInAsync(this WebApplicationFactory<Program> factory, string? email = null, string? displayName = null)
    {
        displayName ??= $"Shopper {Guid.NewGuid():N}"[..16];
        var client = factory.BrowserClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { email = email ?? $"shopper-{Guid.NewGuid():N}@oreel.test", password = "s3cret-pass", displayName });
        if (!response.IsSuccessStatusCode)
        {
            response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "s3cret-pass" });
        }

        // The session lives in HttpOnly cookies held by the client's cookie jar.
        response.EnsureSuccessStatusCode();
        return client;
    }

    public static Task<HttpClient> AdminAsync(this WebApplicationFactory<Program> factory) =>
        factory.SignedInAsync(OreelApiFactory.AdminEmail, "Oreel Admin");

    /// <summary>Creates and publishes a product through the admin API; returns its slug and variant ids by size.</summary>
    public static async Task<(string Slug, Dictionary<string, Guid> Variants)> CreateProductAsync(
        this HttpClient admin, string category, params (string Size, long PriceCents, int Stock)[] variants)
    {
        var name = $"Test product {Guid.NewGuid():N}"[..24];
        var created = await (await admin.PostAsJsonAsync("/api/v1/admin/catalog/products", new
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

        (await admin.PostAsJsonAsync($"/api/v1/admin/catalog/products/{slug}/colors", new { name = "Original", hex = "#D9A441" })).EnsureSuccessStatusCode();
        var ids = new Dictionary<string, Guid>();
        foreach (var (size, price, stock) in variants)
        {
            var variant = await (await admin.PostAsJsonAsync($"/api/v1/admin/catalog/products/{slug}/variants", new
            {
                sku = $"{slug}-{size}".Replace(" ", string.Empty).ToUpperInvariant(),
                color = "Original",
                size,
                priceCents = price,
                stock,
            })).ReadJsonAsync();
            ids[size] = variant.GetProperty("id").GetGuid();
        }

        (await admin.PostAsync($"/api/v1/admin/catalog/products/{slug}/publish", null)).EnsureSuccessStatusCode();
        return (slug, ids);
    }
}
