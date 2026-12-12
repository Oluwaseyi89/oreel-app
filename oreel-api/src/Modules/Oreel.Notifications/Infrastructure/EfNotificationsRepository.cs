using Microsoft.EntityFrameworkCore;
using Oreel.Notifications.Application;
using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Infrastructure;

internal sealed class EfNotificationsRepository(NotificationsDbContext db) : INotificationRepository, INotificationsUnitOfWork
{
    public void Add(Notification notification) => db.Notifications.Add(notification);

    public async Task<IReadOnlyList<Notification>> ListDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken) =>
        await db.Notifications
            .Where(n => n.NextAttemptAt != null && n.NextAttemptAt <= now)
            .OrderBy(n => n.NextAttemptAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Notification> Items, int Total, int Unread)> ListForUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var mine = db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var total = await mine.CountAsync(cancellationToken);
        var unread = await mine.CountAsync(n => n.ReadAt == null, cancellationToken);
        var items = await mine.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total, unread);
    }

    public Task<Notification?> FindForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
