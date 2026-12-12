using Oreel.Reviews.Domain;

namespace Oreel.Reviews.Application;

public interface IReviewRepository
{
    Task<bool> ExistsAsync(Guid productId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Newest first.</summary>
    Task<(IReadOnlyList<Review> Items, int Total)> ListForProductAsync(Guid productId, int skip, int take, CancellationToken cancellationToken);

    void Add(Review review);
}

public interface IReviewsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
