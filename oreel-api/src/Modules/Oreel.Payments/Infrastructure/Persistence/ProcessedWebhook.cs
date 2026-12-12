namespace Oreel.Payments.Infrastructure;

/// <summary>Remembers provider event ids already applied, so redeliveries are ignored.</summary>
internal sealed class ProcessedWebhook
{
    public string Provider { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public DateTimeOffset ProcessedAt { get; set; }
}
