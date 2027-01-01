using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace Oreel.Common.Storage;

/// <summary>Uploads to a public Supabase Storage bucket through its REST API.</summary>
public sealed class SupabaseObjectStorage : IObjectStorage
{
    private readonly HttpClient _http;
    private readonly SupabaseStorageOptions _options;
    private readonly string _objectRoot;

    public SupabaseObjectStorage(HttpClient http, IOptions<SupabaseStorageOptions> options)
    {
        _http = http;
        _options = options.Value;
        _objectRoot = $"{_options.Url.TrimEnd('/')}/storage/v1/object/";
    }

    public async Task<Uri> UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var path = $"{Uri.EscapeDataString(_options.Bucket)}/{ObjectKey.Escape(key)}";

        using var request = new HttpRequestMessage(HttpMethod.Post, _objectRoot + path) { Content = new StreamContent(content) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        request.Headers.Add("apikey", _options.SecretKey);
        if (IsJwt(_options.SecretKey))
        {
            // Legacy service_role keys are JWTs and authorize the request themselves. New sb_secret_ keys
            // are not JWTs: Supabase's gateway accepts them in apikey alone.
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SecretKey);
        }

        // Keys are never reused, so an object can neither be overwritten nor go stale in caches.
        request.Headers.Add("x-upsert", "false");
        request.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = TimeSpan.FromDays(365) };

        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var reason = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new ObjectStorageException(
                $"Supabase Storage refused '{key}' with {(int)response.StatusCode}: {reason[..Math.Min(reason.Length, 300)]}");
        }

        return new Uri($"{_objectRoot}public/{path}");
    }

    private static bool IsJwt(string key) => key.StartsWith("eyJ", StringComparison.Ordinal) && key.Count(c => c == '.') == 2;
}
