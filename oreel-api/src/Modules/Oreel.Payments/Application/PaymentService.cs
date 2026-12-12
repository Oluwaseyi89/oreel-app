using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;
using Oreel.SharedKernel;

namespace Oreel.Payments.Application;

/// <summary>
/// The Payments module's public service. Providers are tried in registration order; the first that
/// supports the method takes the payment.
/// </summary>
public sealed class PaymentService(
    IPaymentRepository payments,
    IPaymentsUnitOfWork unitOfWork,
    IEnumerable<IPaymentProvider> providers,
    IClock clock) : IPaymentService
{
    public async Task<Result<PaymentSession>> StartAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var provider = providers.FirstOrDefault(p => p.Supports(request.Method));
        if (provider is null)
        {
            return PaymentErrors.MethodUnsupported;
        }

        var checkout = await provider.CreateCheckoutAsync(request, cancellationToken);
        if (checkout.IsFailure)
        {
            return checkout.Error;
        }

        var payment = Payment.Start(request, provider.Name, checkout.Value.Reference, clock.UtcNow);
        payments.Add(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new PaymentSession(payment.Id, provider.Name, payment.ProviderReference, checkout.Value.RedirectUrl);
    }

    public async Task<Result> RefundAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var payment = await payments.FindSucceededForOrderAsync(orderId, cancellationToken);
        if (payment is null)
        {
            return PaymentErrors.NotRefundable;
        }

        var provider = providers.FirstOrDefault(p => p.Name == payment.Provider);
        if (provider is null)
        {
            return PaymentErrors.ProviderUnknown;
        }

        var refunded = await provider.RefundAsync(payment, cancellationToken);
        if (refunded.IsFailure)
        {
            return refunded;
        }

        payment.MarkRefunded(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
