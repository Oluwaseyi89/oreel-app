using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Oreel.Payments.Application;
using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;
using Oreel.SharedKernel;

namespace Oreel.Payments.Infrastructure;

public sealed class PaystackOptions
{
    public const string Section = "Payments:Paystack";

    public bool Enabled { get; set; }

    /// <summary>Secret key (sk_live_… / sk_test_…). Keep it in user-secrets or the environment.</summary>
    public string SecretKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://api.paystack.co/";

    /// <summary>Where Paystack sends the shopper after paying.</summary>
    public string CallbackUrl { get; set; } = "http://localhost:4200/orders";
}

/// <summary>
/// Card payments through Paystack (NGN, USD, …). Amounts are already in minor units (kobo, cents).
/// Webhooks are signed with HMAC-SHA512 of the raw body using the secret key.
/// </summary>
public sealed class PaystackPaymentProvider(HttpClient http, IOptions<PaystackOptions> options) : IPaymentProvider
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public string Name => "paystack";

    public string SignatureHeader => "x-paystack-signature";

    public bool Supports(PaymentMethod method) => method == PaymentMethod.Card;

    public async Task<Result<ProviderCheckout>> CreateCheckoutAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var reference = $"ps_{Guid.NewGuid():N}";
        var response = await SendAsync("transaction/initialize", new
        {
            email = request.Email,
            amount = request.AmountMinor,
            currency = request.Currency,
            reference,
            callback_url = options.Value.CallbackUrl,
            metadata = new { order_id = request.OrderId, order_number = request.OrderNumber },
        }, cancellationToken);

        var url = response?.Data?.AuthorizationUrl;
        return response is { Status: true } && url is not null
            ? new ProviderCheckout(reference, url)
            : PaymentErrors.ProviderUnavailable;
    }

    public async Task<Result> RefundAsync(Payment payment, CancellationToken cancellationToken)
    {
        var response = await SendAsync("refund", new { transaction = payment.ProviderReference }, cancellationToken);
        return response is { Status: true } ? Result.Success() : PaymentErrors.ProviderUnavailable;
    }

    public Result<ProviderWebhookEvent> ParseWebhook(string payload, string? signature)
    {
        var expected = Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(options.Value.SecretKey), Encoding.UTF8.GetBytes(payload)));
        if (string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(options.Value.SecretKey)
            || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(signature.ToLowerInvariant())))
        {
            return PaymentErrors.WebhookSignatureInvalid;
        }

        try
        {
            var webhook = JsonSerializer.Deserialize<PaystackWebhook>(payload, Json);
            if (webhook?.Data?.Reference is not { } reference)
            {
                return PaymentErrors.WebhookInvalid;
            }

            var outcome = webhook.Event switch
            {
                "charge.success" => WebhookOutcome.Succeeded,
                "charge.failed" => WebhookOutcome.Failed,
                "refund.processed" => WebhookOutcome.Refunded,
                _ => WebhookOutcome.Ignored,
            };
            return new ProviderWebhookEvent($"{webhook.Event}:{webhook.Data.Id}", reference, outcome, webhook.Data.GatewayResponse);
        }
        catch (JsonException)
        {
            return PaymentErrors.WebhookInvalid;
        }
    }

    private async Task<PaystackResponse?> SendAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.SecretKey);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<PaystackResponse>(Json, cancellationToken)
                : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    private sealed record PaystackResponse(bool Status, PaystackResponseData? Data);

    private sealed record PaystackResponseData(string? AuthorizationUrl);

    private sealed record PaystackWebhook(string Event, PaystackWebhookData? Data);

    private sealed record PaystackWebhookData(long Id, string? Reference, [property: JsonPropertyName("gateway_response")] string? GatewayResponse);
}
