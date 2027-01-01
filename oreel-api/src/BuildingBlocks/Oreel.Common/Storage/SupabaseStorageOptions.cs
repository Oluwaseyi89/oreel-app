using Microsoft.Extensions.Options;

namespace Oreel.Common.Storage;

/// <summary>Where uploads go in Supabase Storage. The bucket must be public for its URLs to be served.</summary>
public sealed class SupabaseStorageOptions
{
    public const string Section = "Storage:Supabase";

    /// <summary>The project URL, e.g. https://abcd.supabase.co.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>A secret key (sb_secret_…) or the legacy service_role key. Server-side only: it bypasses RLS.</summary>
    public string SecretKey { get; set; } = string.Empty;

    public string Bucket { get; set; } = string.Empty;
}

internal sealed class SupabaseStorageOptionsValidator : IValidateOptions<SupabaseStorageOptions>
{
    public ValidateOptionsResult Validate(string? name, SupabaseStorageOptions options)
    {
        List<string> failures = [];
        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http"))
        {
            failures.Add($"{SupabaseStorageOptions.Section}:Url must be the project's URL, e.g. https://abcd.supabase.co.");
        }

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            failures.Add($"{SupabaseStorageOptions.Section}:SecretKey is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Bucket))
        {
            failures.Add($"{SupabaseStorageOptions.Section}:Bucket is required.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
