using Oreel.Payments.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Payments.Domain;

/// <summary>One attempt to charge an order through a provider. Outcomes are final once settled.</summary>
public sealed class Payment : AggregateRoot
{
    private Payment() { }

    public Guid OrderId { get; private set; }
    public string OrderNumber { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Provider { get; private set; } = null!;
    public string ProviderReference { get; private set; } = null!;
    public PaymentMethod Method { get; private set; }
    public long AmountMinor { get; private set; }
    public string Currency { get; private set; } = null!;
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset? SettledAt { get; private set; }
    public DateTimeOffset? RefundedAt { get; private set; }

    public static Payment Start(PaymentRequest request, string provider, string reference, DateTimeOffset at) => new()
    {
        OrderId = request.OrderId,
        OrderNumber = request.OrderNumber,
        Email = request.Email,
        Provider = provider,
        ProviderReference = reference,
        Method = request.Method,
        AmountMinor = request.AmountMinor,
        Currency = request.Currency,
        Status = PaymentStatus.Pending,
        CreatedAt = at,
    };

    public void Succeed(DateTimeOffset at)
    {
        if (Status != PaymentStatus.Pending)
        {
            return;
        }

        Status = PaymentStatus.Succeeded;
        SettledAt = at;
        MarkUpdated();
        Raise(new PaymentSucceeded(Id, OrderId));
    }

    public void Fail(string reason, DateTimeOffset at)
    {
        if (Status != PaymentStatus.Pending)
        {
            return;
        }

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        SettledAt = at;
        MarkUpdated();
        Raise(new PaymentFailed(Id, OrderId, reason));
    }

    public Result MarkRefunded(DateTimeOffset at)
    {
        if (Status == PaymentStatus.Refunded)
        {
            return Result.Success();
        }

        if (Status != PaymentStatus.Succeeded)
        {
            return PaymentErrors.NotRefundable;
        }

        Status = PaymentStatus.Refunded;
        RefundedAt = at;
        MarkUpdated();
        Raise(new PaymentRefunded(Id, OrderId));
        return Result.Success();
    }
}
