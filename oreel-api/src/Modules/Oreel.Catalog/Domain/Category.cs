using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

public sealed class Category : BaseEntity
{
    private Category() { }

    public Category(string slug, Guid departmentId, string label, string silhouette, string tone, int sortOrder)
    {
        if (!Oreel.SharedKernel.Slug.IsValid(slug))
        {
            throw new ArgumentException($"'{slug}' is not a valid slug.", nameof(slug));
        }

        Slug = slug;
        DepartmentId = departmentId;
        Label = label;
        Silhouette = silhouette;
        Tone = tone;
        SortOrder = sortOrder;
    }

    public string Slug { get; private set; } = null!;
    public Guid DepartmentId { get; private set; }
    public string Label { get; private set; } = null!;
    public string Silhouette { get; private set; } = null!;
    public string Tone { get; private set; } = null!;
    public int SortOrder { get; private set; }
}
