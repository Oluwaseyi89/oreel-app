using Oreel.Payments.Domain;

namespace Oreel.Payments.Application;

public interface IPaymentRepository
{
    Task<Payment?> FindByReferenceAsync(string provider, string reference, CancellationToken cancellationToken);

    Task<Payment?> FindSucceededForOrderAsync(Guid orderId, CancellationToken cancellationToken);

    void Add(Payment payment);

    Task<bool> WebhookProcessedAsync(string provider, string eventId, CancellationToken cancellationToken);

    void RecordWebhook(string provider, string eventId, DateTimeOffset at);
}

public interface IPaymentsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
