using Oreel.SharedKernel;

namespace Oreel.Notifications.Application;

/// <summary>Delivers due notifications from the outbox. A failed send is retried later, never lost.</summary>
public sealed class DispatchNotifications(
    INotificationRepository notifications,
    INotificationsUnitOfWork unitOfWork,
    INotificationSender sender,
    IClock clock)
{
    public const int BatchSize = 50;

    /// <returns>How many notifications were delivered.</returns>
    public async Task<int> HandleAsync(CancellationToken cancellationToken)
    {
        var due = await notifications.ListDueAsync(clock.UtcNow, BatchSize, cancellationToken);
        var sent = 0;
        foreach (var notification in due)
        {
            try
            {
                await sender.SendAsync(notification, cancellationToken);
                notification.Delivered(clock.UtcNow);
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                notification.DeliveryFailed(ex.Message, clock.UtcNow);
            }
        }

        if (due.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return sent;
    }
}
