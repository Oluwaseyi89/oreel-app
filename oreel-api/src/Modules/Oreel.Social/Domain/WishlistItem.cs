using Oreel.SharedKernel;

namespace Oreel.Social.Domain;

/// <summary>A product a shopper saved for later.</summary>
public sealed class WishlistItem : BaseEntity
{
    private WishlistItem() { }

    public WishlistItem(Guid userId, Guid productId)
    {
        UserId = userId;
        ProductId = productId;
    }

    public Guid UserId { get; private set; }
    public Guid ProductId { get; private set; }
}
