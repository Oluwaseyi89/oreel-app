using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Oreel.Payments.Application;
using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;
using Oreel.Payments.Infrastructure;

namespace Oreel.Payments.Tests;

public class PaystackProviderTests
{
    private const string Secret = "sk_test_oreel";

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static (PaystackPaymentProvider Provider, StubHandler Handler) Build(HttpStatusCode status = HttpStatusCode.OK, string? body = null)
    {
        var handler = new StubHandler(status, body ?? """{"status":true,"data":{"authorization_url":"https://checkout.paystack.com/abc","reference":"ignored"}}""");
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.paystack.co/") };
        var options = Options.Create(new PaystackOptions { SecretKey = Secret, CallbackUrl = "https://oreel.test/orders" });
        return (new PaystackPaymentProvider(client, options), handler);
    }

    private static string Sign(string payload) =>
        Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(payload)));

    [Fact]
    public async Task Checkout_initialises_a_transaction_in_minor_units()
    {
        var (provider, handler) = Build();
        var request = new PaymentRequest(Guid.CreateVersion7(), "OR123", "ada@oreel.test", 4960000, "NGN", PaymentMethod.Card);

        var checkout = (await provider.CreateCheckoutAsync(request, TestContext.Current.CancellationToken)).Value;

        Assert.Equal("https://checkout.paystack.com/abc", checkout.RedirectUrl);
        Assert.StartsWith("ps_", checkout.Reference);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("/transaction/initialize", handler.Request.RequestUri!.AbsolutePath);
        Assert.Equal($"Bearer {Secret}", handler.Request.Headers.Authorization!.ToString());
        var sent = JsonDocument.Parse(handler.RequestBody!).RootElement;
        Assert.Equal(4960000, sent.GetProperty("amount").GetInt64());
        Assert.Equal("NGN", sent.GetProperty("currency").GetString());
        Assert.Equal(checkout.Reference, sent.GetProperty("reference").GetString());
    }

    [Fact]
    public async Task Gateway_errors_become_provider_unavailable()
    {
        var (provider, _) = Build(HttpStatusCode.BadGateway, "{}");

        var result = await provider.CreateCheckoutAsync(
            new PaymentRequest(Guid.CreateVersion7(), "OR1", "a@oreel.test", 100, "NGN", PaymentMethod.Card), TestContext.Current.CancellationToken);

        Assert.Equal("payments.provider_unavailable", result.Error.Code);
    }

    [Fact]
    public void Charge_success_webhook_verifies_with_sha512()
    {
        var (provider, _) = Build();
        var payload = """{"event":"charge.success","data":{"id":302961,"reference":"ps_abc","status":"success"}}""";

        var parsed = provider.ParseWebhook(payload, Sign(payload)).Value;

        Assert.Equal(WebhookOutcome.Succeeded, parsed.Outcome);
        Assert.Equal("ps_abc", parsed.Reference);
        Assert.Equal("charge.success:302961", parsed.EventId);
        Assert.Equal("payments.webhook_signature_invalid", provider.ParseWebhook(payload, Sign(payload + " ")).Error.Code);
    }

    [Fact]
    public void Unrelated_events_are_ignored()
    {
        var (provider, _) = Build();
        var payload = """{"event":"subscription.create","data":{"id":1,"reference":"x"}}""";

        Assert.Equal(WebhookOutcome.Ignored, provider.ParseWebhook(payload, Sign(payload)).Value.Outcome);
    }

    [Fact]
    public void Paystack_takes_cards_not_crypto()
    {
        var (provider, _) = Build();

        Assert.True(provider.Supports(PaymentMethod.Card));
        Assert.False(provider.Supports(PaymentMethod.Crypto));
    }

    [Fact]
    public async Task Refund_references_the_transaction()
    {
        var (provider, handler) = Build(body: """{"status":true,"data":{}}""");
        var payment = Payment.Start(new PaymentRequest(Guid.CreateVersion7(), "OR1", "a@oreel.test", 100, "NGN", PaymentMethod.Card), "paystack", "ps_abc", DateTimeOffset.UtcNow);

        var result = await provider.RefundAsync(payment, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("/refund", handler.Request!.RequestUri!.AbsolutePath);
        Assert.Equal("ps_abc", JsonDocument.Parse(handler.RequestBody!).RootElement.GetProperty("transaction").GetString());
    }
}
