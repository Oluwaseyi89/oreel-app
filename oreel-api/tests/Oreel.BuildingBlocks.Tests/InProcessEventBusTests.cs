using Microsoft.Extensions.DependencyInjection;
using Oreel.EventBus;
using Oreel.SharedKernel;

namespace Oreel.BuildingBlocks.Tests;

public class InProcessEventBusTests
{
    private sealed record OrderPlaced(string Number) : DomainEvent;

    private sealed class Recorder
    {
        public List<string> Seen { get; } = [];
    }

    private sealed class FirstHandler(Recorder recorder) : IDomainEventHandler<OrderPlaced>
    {
        public Task HandleAsync(OrderPlaced domainEvent, CancellationToken cancellationToken)
        {
            recorder.Seen.Add($"first:{domainEvent.Number}");
            return Task.CompletedTask;
        }
    }

    private sealed class SecondHandler(Recorder recorder) : IDomainEventHandler<OrderPlaced>
    {
        public Task HandleAsync(OrderPlaced domainEvent, CancellationToken cancellationToken)
        {
            recorder.Seen.Add($"second:{domainEvent.Number}");
            return Task.CompletedTask;
        }
    }

    private static (IEventBus Bus, Recorder Recorder) Build()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Recorder>();
        services.AddInProcessEventBus();
        services.AddScoped<IDomainEventHandler<OrderPlaced>, FirstHandler>();
        services.AddScoped<IDomainEventHandler<OrderPlaced>, SecondHandler>();
        var provider = services.BuildServiceProvider();
        return (provider.GetRequiredService<IEventBus>(), provider.GetRequiredService<Recorder>());
    }

    [Fact]
    public async Task Publishes_to_every_registered_handler()
    {
        var (bus, recorder) = Build();

        await bus.PublishAsync(new OrderPlaced("OR-1"), TestContext.Current.CancellationToken);

        Assert.Equal(["first:OR-1", "second:OR-1"], recorder.Seen);
    }

    [Fact]
    public async Task Dispatches_on_runtime_type_when_published_as_base_type()
    {
        var (bus, recorder) = Build();
        DomainEvent evt = new OrderPlaced("OR-2");

        await bus.PublishAsync(evt, TestContext.Current.CancellationToken);

        Assert.Equal(2, recorder.Seen.Count);
    }

    [Fact]
    public async Task Events_without_handlers_are_ignored()
    {
        var services = new ServiceCollection();
        services.AddInProcessEventBus();
        var bus = services.BuildServiceProvider().GetRequiredService<IEventBus>();

        await bus.PublishAsync(new OrderPlaced("OR-3"), TestContext.Current.CancellationToken);
    }
}
