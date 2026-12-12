using Oreel.Social.Domain;

namespace Oreel.Social.Application;

public interface IPickRepository
{
    Task<Pick?> FindBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Most-saved first, newest breaking ties.</summary>
    Task<(IReadOnlyList<Pick> Items, int Total)> ListAsync(int skip, int take, CancellationToken cancellationToken);

    void Add(Pick pick);

    Task<PickSave?> FindSaveAsync(Guid pickId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> SavedPickIdsAsync(Guid userId, IReadOnlyCollection<Guid> pickIds, CancellationToken cancellationToken);

    void Add(PickSave save);

    void Remove(PickSave save);
}

public interface IWishlistRepository
{
    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<WishlistItem>> ListAsync(Guid userId, CancellationToken cancellationToken);

    Task<WishlistItem?> FindAsync(Guid userId, Guid productId, CancellationToken cancellationToken);

    void Add(WishlistItem item);

    void Remove(WishlistItem item);
}

public interface ISocialUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
