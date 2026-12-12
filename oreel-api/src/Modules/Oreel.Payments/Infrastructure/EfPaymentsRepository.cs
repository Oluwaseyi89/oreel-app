using Microsoft.EntityFrameworkCore;
using Oreel.Payments.Application;
using Oreel.Payments.Domain;

namespace Oreel.Payments.Infrastructure;

internal sealed class EfPaymentsRepository(PaymentsDbContext db) : IPaymentRepository, IPaymentsUnitOfWork
{
    public Task<Payment?> FindByReferenceAsync(string provider, string reference, CancellationToken cancellationToken) =>
        db.Payments.FirstOrDefaultAsync(p => p.Provider == provider && p.ProviderReference == reference, cancellationToken);

    public Task<Payment?> FindSucceededForOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == PaymentStatus.Succeeded, cancellationToken);

    public void Add(Payment payment) => db.Payments.Add(payment);

    public Task<bool> WebhookProcessedAsync(string provider, string eventId, CancellationToken cancellationToken) =>
        db.ProcessedWebhooks.AnyAsync(w => w.Provider == provider && w.EventId == eventId, cancellationToken);

    public void RecordWebhook(string provider, string eventId, DateTimeOffset at) =>
        db.ProcessedWebhooks.Add(new ProcessedWebhook { Provider = provider, EventId = eventId, ProcessedAt = at });

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
