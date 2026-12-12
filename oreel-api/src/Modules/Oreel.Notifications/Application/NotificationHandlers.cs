using Oreel.EventBus;
using Oreel.Identity.Contracts;
using Oreel.Notifications.Domain;
using Oreel.Orders.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Notifications.Application;

/// <summary>Turns domain events into shopper notifications, written to the outbox for later delivery.</summary>
public sealed class NotificationHandlers(INotificationRepository notifications, INotificationsUnitOfWork unitOfWork, IClock clock)
    : IDomainEventHandler<UserRegistered>, IDomainEventHandler<OrderPlaced>, IDomainEventHandler<OrderStatusChanged>
{
    public Task HandleAsync(UserRegistered e, CancellationToken cancellationToken) =>
        QueueAsync(e.UserId, e.Email, NotificationKind.Welcome, "Welcome to Oreel",
            $"Hi {FirstName(e.DisplayName)}, your Oreel account is ready. Save picks you love and check out in a tap.", "/", cancellationToken);

    public Task HandleAsync(OrderPlaced e, CancellationToken cancellationToken) =>
        QueueAsync(e.UserId, e.Email, NotificationKind.OrderPlaced, $"We've got your order {e.Number}",
            "Thanks for shopping with Oreel. We'll let you know as soon as your payment is confirmed.", OrderLink(e.Number), cancellationToken);

    public Task HandleAsync(OrderStatusChanged e, CancellationToken cancellationToken)
    {
        var message = e.Status switch
        {
            "Paid" => (NotificationKind.OrderPaid, $"Payment confirmed for {e.Number}", "Your payment went through. We're getting your order ready."),
            "Shipped" => (NotificationKind.OrderShipped, $"{e.Number} is on its way", "Your order has shipped. Track it from your orders page."),
            "Delivered" => (NotificationKind.OrderDelivered, $"{e.Number} was delivered", "Enjoy! Tell other shoppers what you think with a review."),
            "Cancelled" => (NotificationKind.OrderCancelled, $"{e.Number} was cancelled", e.Note ?? "Your order was cancelled and any reserved items released."),
            "Refunded" => (NotificationKind.OrderRefunded, $"Refund issued for {e.Number}", "Your refund is on its way. Banks can take a few days to show it."),
            _ => ((NotificationKind, string, string)?)null,
        };

        return message is var (kind, subject, body)
            ? QueueAsync(e.UserId, e.Email, kind, subject, body, OrderLink(e.Number), cancellationToken)
            : Task.CompletedTask;
    }

    private async Task QueueAsync(Guid userId, string email, NotificationKind kind, string subject, string body, string link, CancellationToken cancellationToken)
    {
        notifications.Add(Notification.Create(new NewNotification(userId, email, kind, subject, body, link, clock.UtcNow)));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string OrderLink(string number) => $"/orders/{number}";

    private static string FirstName(string displayName) =>
        displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";
}
