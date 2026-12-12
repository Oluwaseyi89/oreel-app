using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Oreel.Payments.Application;
using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;
using Oreel.SharedKernel;

namespace Oreel.Payments.Infrastructure;

public sealed class SandboxOptions
{
    public const string Section = "Payments:Sandbox";

    /// <summary>Never enable in production: it accepts any card and crypto payment.</summary>
    public bool Enabled { get; set; }

    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>Where the web app hosts its sandbox "pay" page; the reference is appended.</summary>
    public string CheckoutBaseUrl { get; set; } = "http://localhost:4200/checkout/sandbox";
}

/// <summary>
/// A fake gateway for development and tests. Its webhooks are signed with HMAC-SHA256 exactly like a
/// real provider's, so the whole verification path is exercised.
/// </summary>
public sealed class SandboxPaymentProvider(IOptions<SandboxOptions> options) : IPaymentProvider
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string Name => "sandbox";

    public string SignatureHeader => "X-Sandbox-Signature";

    public bool Supports(PaymentMethod method) => true;

    public Task<Result<ProviderCheckout>> CreateCheckoutAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var reference = $"sbx_{Guid.NewGuid():N}";
        var url = $"{options.Value.CheckoutBaseUrl.TrimEnd('/')}/{reference}";
        return Task.FromResult(Result<ProviderCheckout>.Success(new ProviderCheckout(reference, url)));
    }

    public Task<Result> RefundAsync(Payment payment, CancellationToken cancellationToken) => Task.FromResult(Result.Success());

    public Result<ProviderWebhookEvent> ParseWebhook(string payload, string? signature)
    {
        if (string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(options.Value.WebhookSecret)
            || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(payload)), Encoding.ASCII.GetBytes(signature.ToLowerInvariant())))
        {
            return PaymentErrors.WebhookSignatureInvalid;
        }

        try
        {
            var webhook = JsonSerializer.Deserialize<ProviderWebhookEvent>(payload, Json);
            return webhook is { EventId.Length: > 0, Reference.Length: > 0 } ? webhook : PaymentErrors.WebhookInvalid;
        }
        catch (JsonException)
        {
            return PaymentErrors.WebhookInvalid;
        }
    }

    /// <summary>Lower-case hex HMAC-SHA256 of the payload with the webhook secret.</summary>
    public string Sign(string payload) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Value.WebhookSecret), Encoding.UTF8.GetBytes(payload)));
}
