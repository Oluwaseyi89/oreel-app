using Oreel.Notifications.Application;
using Oreel.Notifications.Domain;
using Oreel.SharedKernel;

namespace Oreel.Notifications.Tests;

internal sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}

internal sealed class InMemoryNotificationStore : INotificationRepository, INotificationsUnitOfWork
{
    public List<Notification> Items { get; } = [];

    public void Add(Notification notification) => Items.Add(notification);

    public Task<IReadOnlyList<Notification>> ListDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Notification>>(Items.Where(n => n.NextAttemptAt <= now).OrderBy(n => n.NextAttemptAt).Take(take).ToList());

    public Task<(IReadOnlyList<Notification> Items, int Total, int Unread)> ListForUserAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var mine = Items.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToList();
        return Task.FromResult<(IReadOnlyList<Notification>, int, int)>((mine.Skip(skip).Take(take).ToList(), mine.Count, mine.Count(n => !n.IsRead)));
    }

    public Task<Notification?> FindForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(n => n.Id == id && n.UserId == userId));

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class RecordingSender : INotificationSender
{
    public List<Notification> Sent { get; } = [];
    public bool Fail { get; set; }

    public Task SendAsync(Notification notification, CancellationToken cancellationToken)
    {
        if (Fail)
        {
            throw new InvalidOperationException("smtp down");
        }

        Sent.Add(notification);
        return Task.CompletedTask;
    }
}
