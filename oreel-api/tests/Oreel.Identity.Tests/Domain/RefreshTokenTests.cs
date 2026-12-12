using Oreel.Identity.Domain;

namespace Oreel.Identity.Tests.Domain;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    [Fact]
    public void New_token_is_active_until_it_expires()
    {
        var token = RefreshToken.Issue(Guid.CreateVersion7(), "h1", Now, Lifetime);

        Assert.True(token.IsActive(Now.AddDays(29)));
        Assert.False(token.IsActive(Now.AddDays(31)));
    }

    [Fact]
    public void Rotation_revokes_the_old_token_and_keeps_the_family()
    {
        var token = RefreshToken.Issue(Guid.CreateVersion7(), "h1", Now, Lifetime);

        var next = token.Rotate("h2", Now.AddHours(1), Lifetime);

        Assert.False(token.IsActive(Now.AddHours(1)));
        Assert.Equal(next.Id, token.ReplacedByTokenId);
        Assert.Equal(token.FamilyId, next.FamilyId);
        Assert.True(next.IsActive(Now.AddHours(1)));
    }

    [Fact]
    public void Revoking_twice_keeps_the_first_revocation_time()
    {
        var token = RefreshToken.Issue(Guid.CreateVersion7(), "h1", Now, Lifetime);

        token.Revoke(Now.AddHours(1));
        token.Revoke(Now.AddHours(2));

        Assert.Equal(Now.AddHours(1), token.RevokedAt);
    }
}
