using System.Security.Cryptography;
using Oreel.Catalog.Contracts;
using Oreel.SharedKernel;
using Oreel.Social.Domain;

namespace Oreel.Social.Application;

public sealed record CreatePickCommand(string Title, string Mood, IReadOnlyList<string> ProductSlugs);

public sealed class CreatePick(IPickRepository picks, ISocialUnitOfWork unitOfWork, ICatalogLookup catalog, PickQueries queries)
{
    public async Task<Result<PickDto>> HandleAsync(Curator curator, CreatePickCommand command, CancellationToken cancellationToken)
    {
        var productIds = new List<Guid>();
        foreach (var slug in command.ProductSlugs ?? [])
        {
            var product = await catalog.FindProductAsync(slug, cancellationToken);
            if (product is null)
            {
                return SocialErrors.ProductUnknown(slug);
            }

            productIds.Add(product.ProductId);
        }

        var created = Pick.Create(command.Title ?? string.Empty, await UniqueSlugAsync(command.Title ?? string.Empty, cancellationToken),
            curator, command.Mood ?? string.Empty, productIds);
        if (created.IsFailure)
        {
            return created.Error;
        }

        picks.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await queries.GetAsync(created.Value.Slug, curator.UserId, cancellationToken);
    }

    private async Task<string> UniqueSlugAsync(string title, CancellationToken cancellationToken)
    {
        var root = Slug.From(title) is { Length: > 0 } slug ? slug[..Math.Min(slug.Length, 60)].TrimEnd('-') : "pick";
        var candidate = root;
        while (await picks.SlugExistsAsync(candidate, cancellationToken))
        {
            candidate = $"{root}-{RandomNumberGenerator.GetInt32(1000, 100000)}";
        }

        return candidate;
    }
}
