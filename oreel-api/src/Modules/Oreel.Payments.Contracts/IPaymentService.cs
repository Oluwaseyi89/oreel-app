using Oreel.SharedKernel;

namespace Oreel.Payments.Contracts;

public enum PaymentMethod
{
    Card,
    Crypto,
}

public sealed record PaymentRequest(
    Guid OrderId,
    string OrderNumber,
    string Email,
    long AmountMinor,
    string Currency,
    PaymentMethod Method);

/// <summary>What the client needs to complete payment with the provider (redirect or embedded).</summary>
public sealed record PaymentSession(Guid PaymentId, string Provider, string Reference, string? RedirectUrl);

/// <summary>Charges and refunds orders. Outcomes arrive later as <see cref="PaymentSucceeded"/> or <see cref="PaymentFailed"/>.</summary>
public interface IPaymentService
{
    Task<Result<PaymentSession>> StartAsync(PaymentRequest request, CancellationToken cancellationToken);

    Task<Result> RefundAsync(Guid orderId, CancellationToken cancellationToken);
}
