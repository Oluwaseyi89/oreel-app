using Microsoft.AspNetCore.Http;
using Oreel.Common.Http;
using Oreel.Common.Security;
using Oreel.Identity.Application;

namespace Oreel.Identity.Api;

/// <summary>What the browser receives after signing in: the profile, never the tokens.</summary>
public sealed record SessionResponse(UserProfileDto User, DateTimeOffset AccessTokenExpiresAt);

/// <summary>
/// Carries the session in HttpOnly, Secure, SameSite=Strict cookies so page scripts can never read
/// the tokens. The refresh token is scoped to /api/v1/auth and only travels to sign-in endpoints.
/// </summary>
public static class AuthCookies
{
    private const string AccessPath = "/api";
    private const string RefreshPath = $"{OreelApiRoutes.Prefix}/auth";

    public static SessionResponse Write(HttpResponse response, AuthResponse session)
    {
        response.Cookies.Append(OreelCookies.AccessToken, session.AccessToken, Options(AccessPath, session.AccessTokenExpiresAt));
        response.Cookies.Append(OreelCookies.RefreshToken, session.RefreshToken, Options(RefreshPath, session.RefreshTokenExpiresAt));
        response.Headers.CacheControl = "no-store";
        return new SessionResponse(session.User, session.AccessTokenExpiresAt);
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(OreelCookies.AccessToken, Options(AccessPath, null));
        response.Cookies.Delete(OreelCookies.RefreshToken, Options(RefreshPath, null));
    }

    public static string? ReadRefreshToken(HttpRequest request) =>
        request.Cookies.TryGetValue(OreelCookies.RefreshToken, out var token) && !string.IsNullOrEmpty(token) ? token : null;

    private static CookieOptions Options(string path, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = path,
        Expires = expires,
        IsEssential = true,
    };
}
