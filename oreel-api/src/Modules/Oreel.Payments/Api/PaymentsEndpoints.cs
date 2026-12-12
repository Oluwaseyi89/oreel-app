using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Common.Http;
using Oreel.Payments.Application;
using Oreel.Payments.Infrastructure;

namespace Oreel.Payments.Api;

public static class PaymentsEndpoints
{
    public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder api)
    {
        var payments = api.MapGroup("/payments").WithTags("Payments");

        // Providers call this; authenticity comes from the signature, not a user session.
        payments.MapPost("/webhooks/{provider}", async (string provider, HttpRequest request, IEnumerable<IPaymentProvider> providers,
            HandlePaymentWebhook handler, CancellationToken ct) =>
        {
            using var reader = new StreamReader(request.Body);
            var payload = await reader.ReadToEndAsync(ct);
            var header = providers.FirstOrDefault(p => string.Equals(p.Name, provider, StringComparison.OrdinalIgnoreCase))?.SignatureHeader;
            var signature = header is null ? null : request.Headers[header].ToString();
            return (await handler.HandleAsync(provider, payload, signature, ct)).ToHttpResult(() => TypedResults.Ok());
        });

        // Development only: lets the web app's sandbox page finish a payment as the provider would.
        if (api.ServiceProvider.GetService<SandboxPaymentProvider>() is not null)
        {
            payments.MapPost("/sandbox/{reference}/{outcome}", async (string reference, WebhookOutcome outcome,
                SandboxPaymentProvider sandbox, HandlePaymentWebhook handler, CancellationToken ct) =>
            {
                var payload = JsonSerializer.Serialize(
                    new ProviderWebhookEvent($"sandbox:{Guid.NewGuid():N}", reference, outcome, outcome == WebhookOutcome.Failed ? "Declined in sandbox" : null),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
                return (await handler.HandleAsync(sandbox.Name, payload, sandbox.Sign(payload), ct)).ToHttpResult(() => TypedResults.Ok());
            });
        }

        return api;
    }
}
