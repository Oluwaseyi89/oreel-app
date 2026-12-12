namespace Oreel.SharedKernel;

/// <summary>
/// Currencies the storefront prices in. Amounts are stored in <see cref="Base"/> minor units
/// and converted at display or checkout time.
/// </summary>
public static class Currencies
{
    public const string Base = "USD";

    public static readonly IReadOnlyList<string> Supported = ["USD", "NGN", "EUR", "GBP"];

    public static bool IsSupported(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Supported.Contains(code.Trim().ToUpperInvariant());

    public static string Normalize(string code) => code.Trim().ToUpperInvariant();
}
