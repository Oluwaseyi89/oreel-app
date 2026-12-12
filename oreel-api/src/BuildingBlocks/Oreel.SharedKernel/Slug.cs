using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Oreel.SharedKernel;

/// <summary>URL-safe identifiers used in public routes (e.g. /product/oud-rose-parfum).</summary>
public static partial class Slug
{
    public static string From(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        var ascii = builder.ToString().ToLowerInvariant();
        return NonAlphanumeric().Replace(ascii, "-").Trim('-');
    }

    public static bool IsValid(string? slug) => !string.IsNullOrEmpty(slug) && Canonical().IsMatch(slug);

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumeric();

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex Canonical();
}
