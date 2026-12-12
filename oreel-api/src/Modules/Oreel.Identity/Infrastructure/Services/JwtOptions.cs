using System.ComponentModel.DataAnnotations;

namespace Oreel.Identity.Infrastructure;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; set; } = "oreel-api";

    [Required]
    public string Audience { get; set; } = "oreel-web";

    /// <summary>HMAC-SHA256 key, at least 32 bytes. Keep it in user-secrets or the environment.</summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 15;
}
