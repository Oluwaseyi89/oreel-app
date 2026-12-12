using Microsoft.EntityFrameworkCore;
using Oreel.Reviews.Application;
using Oreel.Reviews.Domain;

namespace Oreel.Reviews.Infrastructure;

internal sealed class EfReviewsRepository(ReviewsDbContext db) : IReviewRepository, IReviewsUnitOfWork
{
    public Task<bool> ExistsAsync(Guid productId, Guid userId, CancellationToken cancellationToken) =>
        db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId, cancellationToken);

    public async Task<(IReadOnlyList<Review> Items, int Total)> ListForProductAsync(Guid productId, int skip, int take, CancellationToken cancellationToken)
    {
        var query = db.Reviews.AsNoTracking().Where(r => r.ProductId == productId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }

    public void Add(Review review) => db.Reviews.Add(review);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
