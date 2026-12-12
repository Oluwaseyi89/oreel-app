namespace Oreel.SharedKernel;

public abstract record DomainEvent
{
    /// <summary>Unique per event, so handlers can be idempotent.</summary>
    public Guid EventId { get; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
