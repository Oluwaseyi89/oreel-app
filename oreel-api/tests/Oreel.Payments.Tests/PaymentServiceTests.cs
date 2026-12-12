using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;

namespace Oreel.Payments.Tests;

public class PaymentServiceTests
{
    private readonly PaymentsHarness _h = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(PaymentMethod.Card, "cardco")]
    [InlineData(PaymentMethod.Crypto, "coinco")]
    public async Task Starting_a_payment_uses_the_provider_for_the_method(PaymentMethod method, string provider)
    {
        var request = PaymentsHarness.Request(method);

        var session = (await _h.Service.StartAsync(request, Ct)).Value;

        Assert.Equal(provider, session.Provider);
        Assert.Equal($"{provider}-{request.OrderNumber}", session.Reference);
        var payment = Assert.Single(_h.Store.Payments);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(155000, payment.AmountMinor);
    }

    [Fact]
    public async Task Provider_outage_is_reported_and_nothing_is_stored()
    {
        _h.Card.Fail = true;

        var result = await _h.Service.StartAsync(PaymentsHarness.Request(), Ct);

        Assert.Equal("payments.provider_unavailable", result.Error.Code);
        Assert.Empty(_h.Store.Payments);
    }

    [Fact]
    public async Task Refunds_go_to_the_provider_that_took_the_payment()
    {
        var request = PaymentsHarness.Request();
        var session = (await _h.Service.StartAsync(request, Ct)).Value;
        _h.Store.Payments.Single().Succeed(DateTimeOffset.UtcNow);

        var result = await _h.Service.RefundAsync(request.OrderId, Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal([session.Reference], _h.Card.Refunded);
        Assert.Equal(PaymentStatus.Refunded, _h.Store.Payments.Single().Status);
    }

    [Fact]
    public async Task Refunding_an_unpaid_order_is_rejected()
    {
        var result = await _h.Service.RefundAsync(Guid.CreateVersion7(), Ct);

        Assert.Equal("payments.not_refundable", result.Error.Code);
    }
}
