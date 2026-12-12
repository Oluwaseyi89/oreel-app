using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Oreel.Catalog.Application;
using Oreel.Catalog.Contracts;
using Oreel.SharedKernel;
using Oreel.Social.Application;
using Oreel.Social.Domain;

namespace Oreel.Api.Seeding;

public sealed record DemoSeedResult(int ProductsCreated, int PicksCreated);

/// <summary>
/// Loads the web app's demo catalog (demo-catalog.json, exported from oreel-web's mock data) through
/// the normal use cases, so every domain rule applies. Data only: it never touches the schema.
/// Idempotent: products and picks that already exist are skipped. Ratings start empty; they come
/// from real reviews.
/// </summary>
public sealed partial class DemoCatalogSeeder(
    ICatalogLookup catalog,
    CreateProduct createProduct,
    AddColor addColor,
    AddVariant addVariant,
    PublishProduct publish,
    PickQueries picks,
    CreatePick createPick,
    ILogger<DemoCatalogSeeder> logger)
{
    private const int DefaultStock = 24;
    private const int LimitedStock = 3;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<DemoSeedResult> SeedAsync(CancellationToken cancellationToken)
    {
        var data = await LoadAsync(cancellationToken);
        var products = 0;
        foreach (var product in data.Products)
        {
            if (await catalog.FindProductAsync(product.Slug, cancellationToken) is null)
            {
                await SeedProductAsync(product, cancellationToken);
                products++;
            }
        }

        var created = 0;
        foreach (var pick in data.Picks)
        {
            if ((await picks.GetAsync(Slug.From(pick.Title), null, cancellationToken)).IsFailure)
            {
                Ensure(await createPick.HandleAsync(new Curator(CuratorId(pick.CuratorHandle), pick.Curator, pick.CuratorHandle),
                    new CreatePickCommand(pick.Title, pick.Mood, pick.ProductIds), cancellationToken), pick.Slug);
                created++;
            }
        }

        LogSeeded(products, created);
        return new DemoSeedResult(products, created);
    }

    private async Task SeedProductAsync(DemoProduct p, CancellationToken cancellationToken)
    {
        var hazmat = p.Category is "perfume" or "body-mists";
        Ensure(await createProduct.HandleAsync(new CreateProductCommand(p.Name, p.Brand, p.Category, p.Silhouette, p.Description, p.Details,
            IsHazmat: hazmat, IsLimited: p.Badge == "Limited", Slug: p.Slug), cancellationToken), p.Slug);

        foreach (var color in p.Colors)
        {
            Ensure(await addColor.HandleAsync(new AddColorCommand(p.Slug, color.Name, color.Hex), cancellationToken), p.Slug);
        }

        foreach (var color in p.Colors)
        {
            foreach (var size in p.Sizes)
            {
                var price = p.SizePriceCents is not null && p.SizePriceCents.TryGetValue(size, out var sized) ? sized : p.PriceCents;
                var compareAt = price == p.PriceCents ? p.CompareAtCents : null;
                var sku = SkuUnsafe().Replace($"{p.Slug}-{color.Name}-{size}".ToUpperInvariant(), "-");
                Ensure(await addVariant.HandleAsync(new AddVariantCommand(p.Slug, sku, color.Name, size, price, compareAt,
                    p.Badge == "Limited" ? LimitedStock : DefaultStock), cancellationToken), p.Slug);
            }
        }

        Ensure(await publish.HandleAsync(p.Slug, cancellationToken), p.Slug);
    }

    private static async Task<DemoCatalog> LoadAsync(CancellationToken cancellationToken)
    {
        await using var stream = typeof(DemoCatalogSeeder).Assembly.GetManifestResourceStream("Oreel.Api.Seeding.demo-catalog.json")
            ?? throw new InvalidOperationException("demo-catalog.json is not embedded.");
        return await JsonSerializer.DeserializeAsync<DemoCatalog>(stream, Json, cancellationToken)
            ?? throw new InvalidOperationException("demo-catalog.json is empty.");
    }

    /// <summary>Stable id per demo curator so re-seeding never duplicates them.</summary>
    private static Guid CuratorId(string handle) => new(SHA256.HashData(Encoding.UTF8.GetBytes($"oreel-demo-curator:{handle}"))[..16]);

    private static void Ensure(Result result, string slug)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Demo seed failed for '{slug}': {result.Error.Code} {result.Error.Message}");
        }
    }

    [GeneratedRegex("[^A-Z0-9]+")]
    private static partial Regex SkuUnsafe();

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo catalog seeded: {Products} product(s), {Picks} pick(s) created")]
    private partial void LogSeeded(int products, int picks);

    private sealed record DemoCatalog(IReadOnlyList<DemoProduct> Products, IReadOnlyList<DemoPick> Picks);

    private sealed record DemoColor(string Name, string Hex);

    private sealed record DemoProduct(
        string Slug,
        string Name,
        string Brand,
        string Category,
        string Silhouette,
        long PriceCents,
        long? CompareAtCents,
        IReadOnlyList<DemoColor> Colors,
        IReadOnlyList<string> Sizes,
        Dictionary<string, long>? SizePriceCents,
        string? Badge,
        string Description,
        IReadOnlyList<string> Details);

    private sealed record DemoPick(string Slug, string Title, string Curator, string CuratorHandle, IReadOnlyList<string> ProductIds, string Mood);
}
