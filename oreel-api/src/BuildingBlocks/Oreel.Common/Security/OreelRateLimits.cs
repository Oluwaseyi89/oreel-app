namespace Oreel.Common.Security;

public static class OreelRateLimits
{
    /// <summary>Per-IP limit on credential endpoints (register, login, refresh) to slow brute force.</summary>
    public const string Auth = "auth";
}
