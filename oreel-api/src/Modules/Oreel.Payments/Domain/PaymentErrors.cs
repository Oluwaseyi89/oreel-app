using Oreel.SharedKernel;

namespace Oreel.Payments.Domain;

public static class PaymentErrors
{
    public static readonly Error ProviderUnavailable = Error.Conflict("payments.provider_unavailable", "Payments are temporarily unavailable. Please try again.");
    public static readonly Error MethodUnsupported = Error.Validation("payments.method_unsupported", "That payment method is not available.");
    public static readonly Error WebhookSignatureInvalid = Error.Unauthorized("payments.webhook_signature_invalid", "Webhook signature did not verify.");
    public static readonly Error WebhookInvalid = Error.Validation("payments.webhook_invalid", "Webhook payload could not be read.");
    public static readonly Error ProviderUnknown = Error.NotFound("payments.provider_unknown", "No such payment provider.");
    public static readonly Error PaymentNotFound = Error.NotFound("payments.payment_not_found", "No payment matches that reference.");
    public static readonly Error NotRefundable = Error.Conflict("payments.not_refundable", "Only completed payments can be refunded.");
}
