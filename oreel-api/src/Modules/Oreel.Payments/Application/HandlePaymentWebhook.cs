using Oreel.Payments.Domain;
using Oreel.SharedKernel;

namespace Oreel.Payments.Application;

/// <summary>
/// Applies a provider's webhook. Signatures are verified first; each provider event id is processed
/// once, so redeliveries are harmless.
/// </summary>
public sealed class HandlePaymentWebhook(
    IPaymentRepository payments,
    IPaymentsUnitOfWork unitOfWork,
    IEnumerable<IPaymentProvider> providers,
    IClock clock)
{
    public async Task<Result> HandleAsync(string providerName, string payload, string? signature, CancellationToken cancellationToken)
    {
        var provider = providers.FirstOrDefault(p => string.Equals(p.Name, providerName, StringComparison.OrdinalIgnoreCase));
        if (provider is null)
        {
            return PaymentErrors.ProviderUnknown;
        }

        var parsed = provider.ParseWebhook(payload, signature);
        if (parsed.IsFailure)
        {
            return parsed.Error;
        }

        var webhook = parsed.Value;
        if (webhook.Outcome == WebhookOutcome.Ignored || await payments.WebhookProcessedAsync(provider.Name, webhook.EventId, cancellationToken))
        {
            return Result.Success();
        }

        var payment = await payments.FindByReferenceAsync(provider.Name, webhook.Reference, cancellationToken);
        if (payment is null)
        {
            return PaymentErrors.PaymentNotFound;
        }

        switch (webhook.Outcome)
        {
            case WebhookOutcome.Succeeded:
                payment.Succeed(clock.UtcNow);
                break;
            case WebhookOutcome.Failed:
                payment.Fail(webhook.Reason ?? "Payment was declined", clock.UtcNow);
                break;
            case WebhookOutcome.Refunded:
                payment.MarkRefunded(clock.UtcNow);
                break;
        }

        payments.RecordWebhook(provider.Name, webhook.EventId, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
