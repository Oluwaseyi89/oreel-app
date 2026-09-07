using Oreel.SharedKernel;

namespace Oreel.EventBus;

// In-process now; swap the implementation for a broker-backed one (e.g. MassTransit/RabbitMQ)
// later without changing any module's calling code.
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : DomainEvent;
}
