using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oreel.EventBus;
using Oreel.Orders.Application;
using Oreel.Orders.Contracts;
using Oreel.Payments.Contracts;
using Oreel.Persistence;
using Oreel.SharedKernel;

namespace Oreel.Orders.Infrastructure;

public static class OrdersModule
{
    public static IServiceCollection AddOrdersModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddModuleDbContext<OrdersDbContext>(configuration, OrdersDbContext.Schema);

        services.AddOptions<ShippingOptions>().Bind(configuration.GetSection(ShippingOptions.Section));
        services.AddOptions<OrderOptions>().Bind(configuration.GetSection(OrderOptions.Section));
        services.AddOptions<FxOptions>().Bind(configuration.GetSection(FxOptions.Section));

        services.AddScoped<EfOrdersRepository>();
        services.AddScoped<ICartRepository>(sp => sp.GetRequiredService<EfOrdersRepository>());
        services.AddScoped<IOrderRepository>(sp => sp.GetRequiredService<EfOrdersRepository>());
        services.AddScoped<IFxRateRepository>(sp => sp.GetRequiredService<EfOrdersRepository>());
        services.AddScoped<IOrdersUnitOfWork>(sp => sp.GetRequiredService<EfOrdersRepository>());

        services.AddSingleton<ConfiguredShippingPolicy>();
        services.AddSingleton<IShippingRates>(sp => sp.GetRequiredService<ConfiguredShippingPolicy>());
        services.AddSingleton<IShippingRestrictions>(sp => sp.GetRequiredService<ConfiguredShippingPolicy>());
        services.AddSingleton<IOrderNumberGenerator, RandomOrderNumberGenerator>();
        services.AddSingleton<IFxRateSource, ConfiguredFxRateSource>();

        services.AddScoped<IPurchaseVerifier, EfPurchaseVerifier>();

        services.AddScoped<CartViewBuilder>();
        services.AddScoped<CartService>();
        services.AddScoped<PlaceOrder>();
        services.AddScoped<OrderQueries>();
        services.AddScoped<OrderLifecycle>();
        services.AddScoped<ExpireStaleOrders>();
        services.AddScoped<SyncFxRates>();

        services.AddScoped<PaymentOutcomeHandlers>();
        services.AddScoped<IDomainEventHandler<PaymentSucceeded>>(sp => sp.GetRequiredService<PaymentOutcomeHandlers>());
        services.AddScoped<IDomainEventHandler<PaymentFailed>>(sp => sp.GetRequiredService<PaymentOutcomeHandlers>());
        services.AddScoped<IDomainEventHandler<PaymentRefunded>>(sp => sp.GetRequiredService<PaymentOutcomeHandlers>());
        return services;
    }
}
