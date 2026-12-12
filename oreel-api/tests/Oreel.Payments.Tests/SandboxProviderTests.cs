using Oreel.Payments.Application;
using Oreel.Payments.Contracts;

namespace Oreel.Payments.Tests;

public class SandboxProviderTests
{
    [Fact]
    public async Task Checkout_returns_a_reference_and_redirect()
    {
        var request = PaymentsHarness.Request();

        var checkout = (await PaymentsHarness.Sandbox().CreateCheckoutAsync(request, TestContext.Current.CancellationToken)).Value;

        Assert.StartsWith("sbx_", checkout.Reference);
        Assert.Equal($"https://sandbox.oreel.test/pay/{checkout.Reference}", checkout.RedirectUrl);
    }

    [Fact]
    public void Signed_webhooks_verify_and_tampered_ones_do_not()
    {
        var sandbox = PaymentsHarness.Sandbox();
        var payload = PaymentsHarness.Event("evt-1", "sbx_1", "succeeded");
        var signature = sandbox.Sign(payload);

        var parsed = sandbox.ParseWebhook(payload, signature);
        Assert.Equal("sbx_1", parsed.Value.Reference);
        Assert.Equal(WebhookOutcome.Succeeded, parsed.Value.Outcome);

        Assert.Equal("payments.webhook_signature_invalid", sandbox.ParseWebhook(payload.Replace("succeeded", "failed"), signature).Error.Code);
        Assert.Equal("payments.webhook_signature_invalid", PaymentsHarness.Sandbox("other").ParseWebhook(payload, signature).Error.Code);
        Assert.Equal("payments.webhook_signature_invalid", sandbox.ParseWebhook(payload, null).Error.Code);
    }

    [Fact]
    public void Sandbox_accepts_card_and_crypto()
    {
        var sandbox = PaymentsHarness.Sandbox();

        Assert.True(sandbox.Supports(PaymentMethod.Card));
        Assert.True(sandbox.Supports(PaymentMethod.Crypto));
    }
}
