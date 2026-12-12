namespace Oreel.SharedKernel;

public abstract class BaseEntity
{
    /// <summary>Time-ordered (UUIDv7) so primary-key indexes stay append-friendly.</summary>
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; protected set; }

    public void MarkUpdated() => UpdatedAt = DateTimeOffset.UtcNow;
}
