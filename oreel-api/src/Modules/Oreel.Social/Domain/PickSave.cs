using Oreel.SharedKernel;

namespace Oreel.Social.Domain;

/// <summary>A shopper bookmarked a pick.</summary>
public sealed class PickSave : BaseEntity
{
    private PickSave() { }

    public PickSave(Guid pickId, Guid userId)
    {
        PickId = pickId;
        UserId = userId;
    }

    public Guid PickId { get; private set; }
    public Guid UserId { get; private set; }
}
