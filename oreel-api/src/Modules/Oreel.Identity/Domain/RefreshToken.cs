using Oreel.SharedKernel;

namespace Oreel.Identity.Domain;

/// <summary>
/// A long-lived, single-use session credential. Only its hash is stored. Each use rotates it;
/// tokens descended from one sign-in share a family so a replayed token can revoke them all.
/// </summary>
public sealed class RefreshToken : BaseEntity
{
    private RefreshToken() { }

    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public Guid FamilyId { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    public static RefreshToken Issue(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime, Guid? familyId = null)
    {
        var token = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = now + lifetime,
            CreatedAt = now,
        };
        token.FamilyId = familyId ?? token.Id;
        return token;
    }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public RefreshToken Rotate(string newTokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        var next = Issue(UserId, newTokenHash, now, lifetime, FamilyId);
        Revoke(now);
        ReplacedByTokenId = next.Id;
        return next;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
