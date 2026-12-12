using Oreel.SharedKernel;

namespace Oreel.Social.Domain;

/// <summary>A shopper-curated board of products, the social unit of the app.</summary>
public sealed class Pick : AggregateRoot
{
    public const int MaxProducts = 12;

    private Pick() { }

    public string Slug { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public Curator Curator { get; private set; } = null!;
    public string Mood { get; private set; } = null!;
    public List<Guid> ProductIds { get; private set; } = [];
    public int SaveCount { get; private set; }

    public static Result<Pick> Create(string title, string slug, Curator curator, string mood, IEnumerable<Guid> productIds)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return SocialErrors.TitleRequired;
        }

        var products = productIds.Distinct().ToList();
        if (products.Count is 0 or > MaxProducts)
        {
            return SocialErrors.ProductCount;
        }

        return new Pick
        {
            Title = title.Trim(),
            Slug = slug,
            Curator = curator,
            Mood = mood.Trim(),
            ProductIds = products,
        };
    }

    public void RecordSave() => SaveCount++;

    public void RecordUnsave() => SaveCount = Math.Max(0, SaveCount - 1);
}
