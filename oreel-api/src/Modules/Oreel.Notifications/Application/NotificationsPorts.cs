using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Application;

public interface INotificationRepository
{
    void Add(Notification notification);

    /// <summary>Pending notifications whose next attempt is due, oldest first.</summary>
    Task<IReadOnlyList<Notification>> ListDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Notification> Items, int Total, int Unread)> ListForUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    Task<Notification?> FindForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken);
}

public interface INotificationsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Delivers a notification outside the app (email today; SMS or push later). Throws on failure.</summary>
public interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken cancellationToken);
}
