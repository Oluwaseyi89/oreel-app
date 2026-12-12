using Oreel.Identity.Domain;

namespace Oreel.Identity.Application;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>Issues the short-lived bearer token that authenticates API calls.</summary>
public interface IAccessTokenIssuer
{
    AccessToken Issue(User user);
}
