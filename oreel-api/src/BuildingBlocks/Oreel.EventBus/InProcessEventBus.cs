using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Oreel.SharedKernel;

namespace Oreel.EventBus;

/// <summary>Dispatches events to handlers resolved from the current DI scope.</summary>
public sealed class InProcessEventBus(IServiceProvider services) : IEventBus
{
    private static readonly ConcurrentDictionary<Type, Func<IServiceProvider, DomainEvent, CancellationToken, Task>> Dispatchers = new();

    public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : DomainEvent
    {
        // Dispatch on the runtime type so events published as DomainEvent still reach their handlers.
        var dispatch = Dispatchers.GetOrAdd(domainEvent.GetType(), BuildDispatcher);
        return dispatch(services, domainEvent, cancellationToken);
    }

    private static Func<IServiceProvider, DomainEvent, CancellationToken, Task> BuildDispatcher(Type eventType)
    {
        var method = typeof(InProcessEventBus)
            .GetMethod(nameof(DispatchAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(eventType);
        return (Func<IServiceProvider, DomainEvent, CancellationToken, Task>)method
            .CreateDelegate(typeof(Func<IServiceProvider, DomainEvent, CancellationToken, Task>));
    }

    private static async Task DispatchAsync<TEvent>(IServiceProvider services, DomainEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : DomainEvent
    {
        foreach (var handler in services.GetServices<IDomainEventHandler<TEvent>>())
        {
            await handler.HandleAsync((TEvent)domainEvent, cancellationToken);
        }
    }
}
