namespace Oreel.Identity.Application;

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    string DisplayName,
    string Handle,
    string PreferredCurrency,
    IReadOnlyList<string> Roles);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    UserProfileDto User);

public sealed record RegisterCommand(string Email, string Password, string DisplayName);

public sealed record LoginCommand(string Email, string Password);

public sealed record UpdateProfileCommand(string? DisplayName, string? PreferredCurrency);
