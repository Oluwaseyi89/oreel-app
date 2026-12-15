namespace Oreel.Common.Security;

/// <summary>Names shared by the API and the web app for the cookie-based session.</summary>
public static class OreelCookies
{
    /// <summary>HttpOnly JWT access token, sent to every /api route.</summary>
    public const string AccessToken = "oreel_at";

    /// <summary>HttpOnly refresh token, sent only to /api/auth.</summary>
    public const string RefreshToken = "oreel_rt";

    /// <summary>
    /// Header the web app adds to every request. Browsers cannot attach a custom header cross-site
    /// without a CORS preflight, so its presence proves the request came from an allowed origin.
    /// </summary>
    public const string CsrfHeader = "X-Oreel-Csrf";
}
