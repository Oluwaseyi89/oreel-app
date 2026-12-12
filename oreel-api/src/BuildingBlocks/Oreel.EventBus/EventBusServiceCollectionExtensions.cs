using Microsoft.Extensions.DependencyInjection;

namespace Oreel.EventBus;

public static class EventBusServiceCollectionExtensions
{
    public static IServiceCollection AddInProcessEventBus(this IServiceCollection services) =>
        services.AddScoped<IEventBus, InProcessEventBus>();
}
