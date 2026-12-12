namespace Oreel.Common.Security;

/// <summary>Claim types carried in Oreel access tokens (JWT names, not mapped to WS-* URIs).</summary>
public static class OreelClaims
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Handle = "handle";
    public const string Role = "role";
}
