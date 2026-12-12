using Oreel.Common.Paging;
using Oreel.Notifications.Application;
using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Tests;

public class InboxTests
{
    private readonly InMemoryNotificationStore _store = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly Guid _ada = Guid.CreateVersion7();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Inbox Inbox => new(_store, _store, _clock);

    private Notification Add(Guid userId)
    {
        var n = Notification.Create(new NewNotification(userId, "a@oreel.test", NotificationKind.OrderShipped, "Shipped", "Body", "/orders/OR1", _clock.UtcNow));
        _store.Add(n);
        return n;
    }

    [Fact]
    public async Task Inbox_shows_only_my_notifications_with_unread_count()
    {
        Add(_ada);
        Add(_ada);
        Add(Guid.CreateVersion7());

        var inbox = await Inbox.ListAsync(_ada, PageRequest.Create(1, 20), Ct);

        Assert.Equal(2, inbox.Page.TotalCount);
        Assert.Equal(2, inbox.Unread);
    }

    [Fact]
    public async Task Marking_read_is_scoped_to_the_owner()
    {
        var mine = Add(_ada);
        var theirs = Add(Guid.CreateVersion7());

        Assert.True((await Inbox.MarkReadAsync(mine.Id, _ada, Ct)).IsSuccess);
        Assert.Equal("notifications.not_found", (await Inbox.MarkReadAsync(theirs.Id, _ada, Ct)).Error.Code);
        Assert.True(mine.IsRead);
        Assert.False(theirs.IsRead);
    }
}
