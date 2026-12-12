using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oreel.EventBus;
using Oreel.Persistence;
using Oreel.SharedKernel;

namespace Oreel.BuildingBlocks.Tests;

public class DomainEventDispatchTests
{
    private sealed record WidgetMade(Guid WidgetId) : DomainEvent;

    private sealed class Widget : AggregateRoot
    {
        public static Widget Make()
        {
            var widget = new Widget();
            widget.Raise(new WidgetMade(widget.Id));
            return widget;
        }
    }

    private sealed class WidgetContext(DbContextOptions<WidgetContext> options) : DbContext(options)
    {
        public DbSet<Widget> Widgets => Set<Widget>();
    }

    private sealed class RecordingBus : IEventBus
    {
        public List<DomainEvent> Published { get; } = [];

        public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
            where TEvent : DomainEvent
        {
            Published.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    private static (WidgetContext Db, RecordingBus Bus) Build()
    {
        var bus = new RecordingBus();
        var services = new ServiceCollection();
        services.AddSingleton<IEventBus>(bus);
        services.AddScoped<DomainEventDispatchInterceptor>();
        services.AddDbContext<WidgetContext>((sp, options) => options
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(sp.GetRequiredService<DomainEventDispatchInterceptor>()));
        var scope = services.BuildServiceProvider().CreateScope();
        return (scope.ServiceProvider.GetRequiredService<WidgetContext>(), bus);
    }

    [Fact]
    public async Task Events_are_published_after_save_and_cleared()
    {
        var (db, bus) = Build();
        var widget = Widget.Make();
        db.Widgets.Add(widget);

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var published = Assert.Single(bus.Published);
        Assert.Equal(widget.Id, Assert.IsType<WidgetMade>(published).WidgetId);
        Assert.Empty(widget.DomainEvents);
    }

    [Fact]
    public async Task Saving_again_does_not_republish()
    {
        var (db, bus) = Build();
        db.Widgets.Add(Widget.Make());
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Single(bus.Published);
    }
}
