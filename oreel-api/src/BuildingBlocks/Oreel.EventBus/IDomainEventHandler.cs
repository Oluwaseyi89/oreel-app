using Oreel.SharedKernel;

namespace Oreel.EventBus;

/// <summary>Reacts to one kind of domain event. Modules register as many as they need.</summary>
public interface IDomainEventHandler<in TEvent> where TEvent : DomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
