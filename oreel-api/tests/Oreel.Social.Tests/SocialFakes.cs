using Oreel.Catalog.Contracts;
using Oreel.Social.Application;
using Oreel.Social.Domain;

namespace Oreel.Social.Tests;

internal sealed class FakeCatalog : ICatalogLookup
{
    public List<ProductSummary> Products { get; } = [];

    public ProductSummary Add(string slug)
    {
        var product = new ProductSummary(Guid.CreateVersion7(), slug, slug, "Brand", 1000, "dress", "#000000");
        Products.Add(product);
        return product;
    }

    public Task<IReadOnlyList<VariantSnapshot>> GetVariantsAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VariantSnapshot>>([]);

    public Task<IReadOnlyList<ProductSummary>> GetProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductSummary>>(Products.Where(p => productIds.Contains(p.ProductId)).ToList());

    public Task<ProductSummary?> FindProductAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Slug == slug));
}

internal sealed class InMemorySocialStore : IPickRepository, IWishlistRepository, ISocialUnitOfWork
{
    public List<Pick> Picks { get; } = [];
    public List<PickSave> Saves { get; } = [];
    public List<WishlistItem> Wishlist { get; } = [];
    public int Commits { get; private set; }

    public Task<Pick?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Picks.FirstOrDefault(p => p.Slug == slug));

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Picks.Any(p => p.Slug == slug));

    public Task<(IReadOnlyList<Pick> Items, int Total)> ListAsync(int skip, int take, CancellationToken cancellationToken) =>
        Task.FromResult<(IReadOnlyList<Pick>, int)>((Picks.OrderByDescending(p => p.SaveCount).Skip(skip).Take(take).ToList(), Picks.Count));

    public void Add(Pick pick) => Picks.Add(pick);

    public Task<PickSave?> FindSaveAsync(Guid pickId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Saves.FirstOrDefault(s => s.PickId == pickId && s.UserId == userId));

    public Task<IReadOnlySet<Guid>> SavedPickIdsAsync(Guid userId, IReadOnlyCollection<Guid> pickIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(Saves.Where(s => s.UserId == userId && pickIds.Contains(s.PickId)).Select(s => s.PickId).ToHashSet());

    public void Add(PickSave save) => Saves.Add(save);

    public void Remove(PickSave save) => Saves.Remove(save);

    public Task<IReadOnlyList<WishlistItem>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WishlistItem>>(Wishlist.Where(w => w.UserId == userId).OrderByDescending(w => w.CreatedAt).ToList());

    public Task<WishlistItem?> FindAsync(Guid userId, Guid productId, CancellationToken cancellationToken) =>
        Task.FromResult(Wishlist.FirstOrDefault(w => w.UserId == userId && w.ProductId == productId));

    public void Add(WishlistItem item) => Wishlist.Add(item);

    public void Remove(WishlistItem item) => Wishlist.Remove(item);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Commits++;
        return Task.CompletedTask;
    }
}
