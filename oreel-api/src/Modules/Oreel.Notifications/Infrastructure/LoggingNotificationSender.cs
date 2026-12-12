using Microsoft.Extensions.Logging;
using Oreel.Notifications.Application;
using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Infrastructure;

/// <summary>
/// Development sender: writes the message to the log instead of emailing it. Swap in an SMTP or
/// email-API sender by registering another <see cref="INotificationSender"/>.
/// </summary>
internal sealed partial class LoggingNotificationSender(ILogger<LoggingNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(Notification notification, CancellationToken cancellationToken)
    {
        LogSent(notification.Kind, notification.Id, notification.Subject);
        return Task.CompletedTask;
    }

    // The recipient address is deliberately not logged.
    [LoggerMessage(Level = LogLevel.Information, Message = "Notification {Kind} {NotificationId} delivered: {Subject}")]
    private partial void LogSent(NotificationKind kind, Guid notificationId, string subject);
}
