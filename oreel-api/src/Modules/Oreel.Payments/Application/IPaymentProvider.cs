using System.Text.Json.Serialization;
using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;
using Oreel.SharedKernel;

namespace Oreel.Payments.Application;

public sealed record ProviderCheckout(string Reference, string? RedirectUrl);

[JsonConverter(typeof(JsonStringEnumConverter<WebhookOutcome>))]
public enum WebhookOutcome
{
    Succeeded,
    Failed,
    Refunded,
    Ignored,
}

/// <summary>A provider notification, normalised: which payment, and what happened to it.</summary>
public sealed record ProviderWebhookEvent(string EventId, string Reference, WebhookOutcome Outcome, string? Reason);

/// <summary>
/// One payment gateway (sandbox, Paystack, Stripe, Coinbase Commerce…). Add a gateway by implementing
/// this and registering it; nothing else changes.
/// </summary>
public interface IPaymentProvider
{
    string Name { get; }

    /// <summary>HTTP header that carries the webhook signature.</summary>
    string SignatureHeader { get; }

    bool Supports(PaymentMethod method);

    Task<Result<ProviderCheckout>> CreateCheckoutAsync(PaymentRequest request, CancellationToken cancellationToken);

    Task<Result> RefundAsync(Payment payment, CancellationToken cancellationToken);

    /// <summary>Verifies the signature, then normalises the payload.</summary>
    Result<ProviderWebhookEvent> ParseWebhook(string payload, string? signature);
}
