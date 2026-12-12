using Microsoft.EntityFrameworkCore;
using Oreel.Social.Application;
using Oreel.Social.Domain;

namespace Oreel.Social.Infrastructure;

internal sealed class EfSocialRepository(SocialDbContext db) : IPickRepository, IWishlistRepository, ISocialUnitOfWork
{
    public Task<Pick?> FindBySlugAsync(string slug, CancellationToken cancellationToken) =>
        db.Picks.FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        db.Picks.AnyAsync(p => p.Slug == slug, cancellationToken);

    public async Task<(IReadOnlyList<Pick> Items, int Total)> ListAsync(int skip, int take, CancellationToken cancellationToken)
    {
        var total = await db.Picks.CountAsync(cancellationToken);
        var items = await db.Picks.AsNoTracking()
            .OrderByDescending(p => p.SaveCount).ThenByDescending(p => p.CreatedAt).ThenBy(p => p.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public void Add(Pick pick) => db.Picks.Add(pick);

    public Task<PickSave?> FindSaveAsync(Guid pickId, Guid userId, CancellationToken cancellationToken) =>
        db.PickSaves.FirstOrDefaultAsync(s => s.PickId == pickId && s.UserId == userId, cancellationToken);

    public async Task<IReadOnlySet<Guid>> SavedPickIdsAsync(Guid userId, IReadOnlyCollection<Guid> pickIds, CancellationToken cancellationToken) =>
        (await db.PickSaves.Where(s => s.UserId == userId && pickIds.Contains(s.PickId)).Select(s => s.PickId).ToListAsync(cancellationToken))
            .ToHashSet();

    public void Add(PickSave save) => db.PickSaves.Add(save);

    public void Remove(PickSave save) => db.PickSaves.Remove(save);

    public async Task<IReadOnlyList<WishlistItem>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.WishlistItems.AsNoTracking().Where(w => w.UserId == userId).OrderByDescending(w => w.CreatedAt).ToListAsync(cancellationToken);

    public Task<WishlistItem?> FindAsync(Guid userId, Guid productId, CancellationToken cancellationToken) =>
        db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId, cancellationToken);

    public void Add(WishlistItem item) => db.WishlistItems.Add(item);

    public void Remove(WishlistItem item) => db.WishlistItems.Remove(item);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
