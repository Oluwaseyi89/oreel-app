using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;

namespace Oreel.Payments.Tests;

public class PaymentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private static Payment NewPayment() =>
        Payment.Start(new PaymentRequest(Guid.CreateVersion7(), "OR1", "a@oreel.test", 155000, "NGN", PaymentMethod.Card), "sandbox", "ref-1", Now);

    [Fact]
    public void Success_raises_one_event_even_if_repeated()
    {
        var payment = NewPayment();

        payment.Succeed(Now);
        payment.Succeed(Now);

        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        var evt = Assert.IsType<PaymentSucceeded>(Assert.Single(payment.DomainEvents));
        Assert.Equal(payment.OrderId, evt.OrderId);
    }

    [Fact]
    public void Failure_records_the_reason()
    {
        var payment = NewPayment();

        payment.Fail("card declined", Now);

        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal("card declined", payment.FailureReason);
        Assert.IsType<PaymentFailed>(Assert.Single(payment.DomainEvents));
    }

    [Fact]
    public void A_settled_payment_cannot_flip_outcome()
    {
        var payment = NewPayment();
        payment.Succeed(Now);

        payment.Fail("late failure", Now);

        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
    }

    [Fact]
    public void Only_succeeded_payments_can_be_refunded()
    {
        var pending = NewPayment();
        Assert.Equal("payments.not_refundable", pending.MarkRefunded(Now).Error.Code);

        var paid = NewPayment();
        paid.Succeed(Now);
        Assert.True(paid.MarkRefunded(Now).IsSuccess);
        Assert.Equal(PaymentStatus.Refunded, paid.Status);
        Assert.IsType<PaymentRefunded>(paid.DomainEvents.Last());
    }
}
