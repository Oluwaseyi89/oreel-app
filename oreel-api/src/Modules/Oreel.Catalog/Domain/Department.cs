using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

/// <summary>A business line (fashion, hair, beauty, fragrance) and the vocabulary its screens use.</summary>
public sealed class Department : BaseEntity
{
    private Department() { }

    public Department(string slug, string label, string tagline, string silhouette, string tone,
        OptionLabels labels, ReturnPolicy returns, int sortOrder)
    {
        if (!Oreel.SharedKernel.Slug.IsValid(slug))
        {
            throw new ArgumentException($"'{slug}' is not a valid slug.", nameof(slug));
        }

        Slug = slug;
        Label = label;
        Tagline = tagline;
        Silhouette = silhouette;
        Tone = tone;
        Labels = labels;
        Returns = returns;
        SortOrder = sortOrder;
    }

    public string Slug { get; private set; } = null!;
    public string Label { get; private set; } = null!;
    public string Tagline { get; private set; } = null!;
    public string Silhouette { get; private set; } = null!;
    public string Tone { get; private set; } = null!;
    public OptionLabels Labels { get; private set; } = null!;
    public ReturnPolicy Returns { get; private set; } = null!;
    public int SortOrder { get; private set; }
}
