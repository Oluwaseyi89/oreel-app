using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

public sealed class Brand : BaseEntity
{
    private Brand() { }

    public Brand(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Slug = Oreel.SharedKernel.Slug.From(Name);
    }

    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
}
