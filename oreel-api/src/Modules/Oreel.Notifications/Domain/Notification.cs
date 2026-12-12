using Oreel.SharedKernel;

namespace Oreel.Notifications.Domain;

public sealed record NewNotification(Guid UserId, string Email, NotificationKind Kind, string Subject, string Body, string? Link, DateTimeOffset At);

/// <summary>
/// A message to one shopper: shown in their in-app inbox and delivered by email through the outbox.
/// Reading and delivery are tracked independently.
/// </summary>
public sealed class Notification : BaseEntity
{
    public const int MaxAttempts = 6;

    private Notification() { }

    public Guid UserId { get; private set; }
    public string Email { get; private set; } = null!;
    public NotificationKind Kind { get; private set; }
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;

    /// <summary>Web app route to open, e.g. /orders/OR7K3M9QXT.</summary>
    public string? Link { get; private set; }

    public DeliveryStatus Delivery { get; private set; }
    public int Attempts { get; private set; }

    /// <summary>When the outbox should next try to deliver; null once settled.</summary>
    public DateTimeOffset? NextAttemptAt { get; private set; }

    public string? LastError { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt is not null;

    public static Notification Create(NewNotification n) => new()
    {
        UserId = n.UserId,
        Email = n.Email,
        Kind = n.Kind,
        Subject = n.Subject,
        Body = n.Body,
        Link = n.Link,
        Delivery = DeliveryStatus.Pending,
        NextAttemptAt = n.At,
        CreatedAt = n.At,
    };

    public void Delivered(DateTimeOffset at)
    {
        Delivery = DeliveryStatus.Sent;
        SentAt = at;
        NextAttemptAt = null;
        Attempts++;
        MarkUpdated();
    }

    /// <summary>Retries after 1, 2, 4, 8… minutes, then gives up.</summary>
    public void DeliveryFailed(string error, DateTimeOffset at)
    {
        Attempts++;
        LastError = error.Length > 500 ? error[..500] : error;
        if (Attempts >= MaxAttempts)
        {
            Delivery = DeliveryStatus.Failed;
            NextAttemptAt = null;
        }
        else
        {
            NextAttemptAt = at.AddMinutes(Math.Pow(2, Attempts - 1));
        }

        MarkUpdated();
    }

    public void MarkRead(DateTimeOffset at)
    {
        ReadAt ??= at;
        MarkUpdated();
    }
}
