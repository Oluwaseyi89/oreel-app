using Microsoft.Extensions.Options;
using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

/// <summary>Creates access/refresh token pairs. Callers persist via their unit of work.</summary>
public sealed class SessionIssuer(
    IRefreshTokenRepository tokens,
    IAccessTokenIssuer accessTokens,
    IClock clock,
    IOptions<AccountOptions> options)
{
    private TimeSpan Lifetime => TimeSpan.FromDays(options.Value.RefreshTokenDays);

    public AuthResponse Start(User user)
    {
        var secret = RefreshTokenSecret.Generate();
        var token = RefreshToken.Issue(user.Id, RefreshTokenSecret.Hash(secret), clock.UtcNow, Lifetime);
        tokens.Add(token);
        return Respond(user, secret, token);
    }

    public AuthResponse Rotate(User user, RefreshToken current)
    {
        var secret = RefreshTokenSecret.Generate();
        var next = current.Rotate(RefreshTokenSecret.Hash(secret), clock.UtcNow, Lifetime);
        tokens.Add(next);
        return Respond(user, secret, next);
    }

    private AuthResponse Respond(User user, string secret, RefreshToken token)
    {
        var access = accessTokens.Issue(user);
        return new AuthResponse(access.Token, access.ExpiresAt, secret, token.ExpiresAt, user.ToProfile());
    }
}

internal static class UserProfileMapping
{
    public static UserProfileDto ToProfile(this User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Handle, user.PreferredCurrency, user.Roles);
}
