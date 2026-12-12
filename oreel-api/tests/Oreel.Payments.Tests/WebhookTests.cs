using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;

namespace Oreel.Payments.Tests;

public class WebhookTests
{
    private readonly PaymentsHarness _h = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<PaymentSession> StartedAsync() => (await _h.Service.StartAsync(PaymentsHarness.Request(), Ct)).Value;

    [Fact]
    public async Task Verified_success_marks_the_payment_succeeded()
    {
        var session = await StartedAsync();

        var result = await _h.Webhooks.HandleAsync("cardco", PaymentsHarness.Event("evt-1", session.Reference, "succeeded"), "ok", Ct);

        Assert.True(result.IsSuccess);
        var payment = _h.Store.Payments.Single();
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.IsType<PaymentSucceeded>(Assert.Single(payment.DomainEvents));
    }

    [Fact]
    public async Task Redelivered_events_are_ignored()
    {
        var session = await StartedAsync();
        var payload = PaymentsHarness.Event("evt-1", session.Reference, "succeeded");

        await _h.Webhooks.HandleAsync("cardco", payload, "ok", Ct);
        _h.Store.Payments.Single().ClearDomainEvents();
        var again = await _h.Webhooks.HandleAsync("cardco", payload, "ok", Ct);

        Assert.True(again.IsSuccess);
        Assert.Empty(_h.Store.Payments.Single().DomainEvents);
    }

    [Fact]
    public async Task Failure_outcome_fails_the_payment()
    {
        var session = await StartedAsync();

        await _h.Webhooks.HandleAsync("cardco", PaymentsHarness.Event("evt-2", session.Reference, "failed", "insufficient funds"), "ok", Ct);

        Assert.Equal("insufficient funds", _h.Store.Payments.Single().FailureReason);
    }

    [Fact]
    public async Task Bad_signature_is_unauthorized()
    {
        var session = await StartedAsync();

        var result = await _h.Webhooks.HandleAsync("cardco", PaymentsHarness.Event("evt-3", session.Reference, "succeeded"), "forged", Ct);

        Assert.Equal("payments.webhook_signature_invalid", result.Error.Code);
        Assert.Equal(PaymentStatus.Pending, _h.Store.Payments.Single().Status);
    }

    [Fact]
    public async Task Unknown_provider_or_reference_is_not_found()
    {
        Assert.Equal("payments.provider_unknown", (await _h.Webhooks.HandleAsync("nope", "{}", "ok", Ct)).Error.Code);
        Assert.Equal("payments.payment_not_found",
            (await _h.Webhooks.HandleAsync("cardco", PaymentsHarness.Event("evt-4", "missing", "succeeded"), "ok", Ct)).Error.Code);
    }
}
