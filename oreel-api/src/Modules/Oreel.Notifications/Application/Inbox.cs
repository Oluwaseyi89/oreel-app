using Oreel.Common.Paging;
using Oreel.Notifications.Domain;
using Oreel.SharedKernel;

namespace Oreel.Notifications.Application;

public sealed record NotificationDto(Guid Id, string Kind, string Subject, string Body, string? Link, bool Read, DateTimeOffset CreatedAt);

public sealed record InboxDto(PagedResult<NotificationDto> Page, int Unread);

/// <summary>The shopper's in-app notifications.</summary>
public sealed class Inbox(INotificationRepository notifications, INotificationsUnitOfWork unitOfWork, IClock clock)
{
    public static readonly Error NotFound = Error.NotFound("notifications.not_found", "Notification not found.");

    public async Task<InboxDto> ListAsync(Guid userId, PageRequest page, CancellationToken cancellationToken)
    {
        var (items, total, unread) = await notifications.ListForUserAsync(userId, page.Skip, page.PageSize, cancellationToken);
        var dtos = items.Select(n => new NotificationDto(n.Id, n.Kind.ToString(), n.Subject, n.Body, n.Link, n.IsRead, n.CreatedAt)).ToList();
        return new InboxDto(new PagedResult<NotificationDto>(dtos, page.Page, page.PageSize, total), unread);
    }

    public async Task<Result> MarkReadAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var notification = await notifications.FindForUserAsync(id, userId, cancellationToken);
        if (notification is null)
        {
            return NotFound;
        }

        notification.MarkRead(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
