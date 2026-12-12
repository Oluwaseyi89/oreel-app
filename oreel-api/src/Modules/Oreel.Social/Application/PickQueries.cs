using Oreel.Catalog.Contracts;
using Oreel.Common.Paging;
using Oreel.SharedKernel;
using Oreel.Social.Domain;

namespace Oreel.Social.Application;

public sealed record PickDto(
    Guid Id,
    string Slug,
    string Title,
    string Curator,
    string CuratorHandle,
    string Mood,
    int Saves,
    bool SavedByMe,
    IReadOnlyList<ProductSummary> Products);

public sealed class PickQueries(IPickRepository picks, ICatalogLookup catalog)
{
    public async Task<PagedResult<PickDto>> ListAsync(PageRequest page, Guid? viewerId, CancellationToken cancellationToken)
    {
        var (items, total) = await picks.ListAsync(page.Skip, page.PageSize, cancellationToken);
        return new PagedResult<PickDto>(await MapAsync(items, viewerId, cancellationToken), page.Page, page.PageSize, total);
    }

    public async Task<Result<PickDto>> GetAsync(string slug, Guid? viewerId, CancellationToken cancellationToken)
    {
        var pick = await picks.FindBySlugAsync(slug, cancellationToken);
        return pick is null ? SocialErrors.PickNotFound(slug) : (await MapAsync([pick], viewerId, cancellationToken))[0];
    }

    private async Task<IReadOnlyList<PickDto>> MapAsync(IReadOnlyList<Pick> items, Guid? viewerId, CancellationToken cancellationToken)
    {
        var products = (await catalog.GetProductsAsync(items.SelectMany(p => p.ProductIds).ToList(), cancellationToken))
            .ToDictionary(p => p.ProductId);
        var saved = viewerId is { } viewer
            ? await picks.SavedPickIdsAsync(viewer, items.Select(p => p.Id).ToList(), cancellationToken)
            : new HashSet<Guid>();

        return items.Select(pick => new PickDto(
                pick.Id,
                pick.Slug,
                pick.Title,
                pick.Curator.Name,
                pick.Curator.Handle,
                pick.Mood,
                pick.SaveCount,
                saved.Contains(pick.Id),
                pick.ProductIds.Where(products.ContainsKey).Select(id => products[id]).ToList()))
            .ToList();
    }
}
