namespace Oreel.SharedKernel;

public abstract record DomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
