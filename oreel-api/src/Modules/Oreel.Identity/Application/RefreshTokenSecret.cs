using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Oreel.Identity.Application;

/// <summary>Opaque refresh token secrets: 256 random bits, stored only as a SHA-256 hash.</summary>
public static class RefreshTokenSecret
{
    public static string Generate() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}
