using Microsoft.Extensions.Options;
using Oreel.Payments.Application;
using Oreel.Payments.Contracts;
using Oreel.Payments.Domain;
using Oreel.Payments.Infrastructure;
using Oreel.SharedKernel;

namespace Oreel.Payments.Tests;

internal sealed class InMemoryPaymentsStore : IPaymentRepository, IPaymentsUnitOfWork
{
    public List<Payment> Payments { get; } = [];
    public HashSet<(string Provider, string EventId)> Processed { get; } = [];
    public int Commits { get; private set; }

    public Task<Payment?> FindByReferenceAsync(string provider, string reference, CancellationToken cancellationToken) =>
        Task.FromResult(Payments.FirstOrDefault(p => p.Provider == provider && p.ProviderReference == reference));

    public Task<Payment?> FindSucceededForOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        Task.FromResult(Payments.FirstOrDefault(p => p.OrderId == orderId && p.Status == PaymentStatus.Succeeded));

    public void Add(Payment payment) => Payments.Add(payment);

    public Task<bool> WebhookProcessedAsync(string provider, string eventId, CancellationToken cancellationToken) =>
        Task.FromResult(Processed.Contains((provider, eventId)));

    public void RecordWebhook(string provider, string eventId, DateTimeOffset at) => Processed.Add((provider, eventId));

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Commits++;
        return Task.CompletedTask;
    }
}

internal sealed class ScriptedProvider(string name, PaymentMethod method) : IPaymentProvider
{
    public bool Fail { get; set; }
    public List<string> Refunded { get; } = [];

    public string Name => name;

    public string SignatureHeader => "X-Test-Signature";

    public bool Supports(PaymentMethod paymentMethod) => paymentMethod == method;

    public Task<Result<ProviderCheckout>> CreateCheckoutAsync(PaymentRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Fail
            ? Result<ProviderCheckout>.Failure(PaymentErrors.ProviderUnavailable)
            : Result<ProviderCheckout>.Success(new ProviderCheckout($"{name}-{request.OrderNumber}", $"https://{name}.test/pay")));

    public Task<Result> RefundAsync(Payment payment, CancellationToken cancellationToken)
    {
        Refunded.Add(payment.ProviderReference);
        return Task.FromResult(Result.Success());
    }

    public Result<ProviderWebhookEvent> ParseWebhook(string payload, string? signature) =>
        signature == "ok"
            ? System.Text.Json.JsonSerializer.Deserialize<ProviderWebhookEvent>(payload, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!
            : PaymentErrors.WebhookSignatureInvalid;
}

internal sealed class PaymentsHarness
{
    public InMemoryPaymentsStore Store { get; } = new();
    public ScriptedProvider Card { get; } = new("cardco", PaymentMethod.Card);
    public ScriptedProvider Crypto { get; } = new("coinco", PaymentMethod.Crypto);
    public SystemClock Clock { get; } = new();

    public PaymentService Service => new(Store, Store, [Card, Crypto], Clock);

    public HandlePaymentWebhook Webhooks => new(Store, Store, [Card, Crypto], Clock);

    public static PaymentRequest Request(PaymentMethod method = PaymentMethod.Card) =>
        new(Guid.CreateVersion7(), $"OR{Random.Shared.Next(1000, 9999)}", "a@oreel.test", 155000, "NGN", method);

    public static string Event(string eventId, string reference, string outcome, string? reason = null) =>
        System.Text.Json.JsonSerializer.Serialize(new { eventId, reference, outcome, reason }, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

    public static SandboxPaymentProvider Sandbox(string secret = "sandbox-secret") =>
        new(Options.Create(new SandboxOptions { WebhookSecret = secret, CheckoutBaseUrl = "https://sandbox.oreel.test/pay" }));
}
