using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oreel.Catalog.Application;
using Oreel.Catalog.Contracts;
using Oreel.Common.Storage;
using Oreel.EventBus;
using Oreel.Persistence;
using Oreel.Reviews.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Infrastructure;

public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddModuleDbContext<CatalogDbContext>(configuration, CatalogDbContext.Schema);

        services.AddScoped<EfProductRepository>();
        services.AddScoped<IProductRepository>(sp => sp.GetRequiredService<EfProductRepository>());
        services.AddScoped<ITaxonomyRepository>(sp => sp.GetRequiredService<EfProductRepository>());
        services.AddScoped<ICatalogUnitOfWork>(sp => sp.GetRequiredService<EfProductRepository>());
        services.AddScoped<ICatalogReader, EfCatalogReader>();

        // Public contracts used by other modules.
        services.AddScoped<ICatalogLookup, EfCatalogLookup>();
        services.AddScoped<IInventory, EfInventory>();

        services.AddScoped<ProductDtoMapper>();
        services.AddScoped<ListDepartments>();
        services.AddScoped<BrowseProducts>();
        services.AddScoped<GetProduct>();
        services.AddScoped<CreateProduct>();
        services.AddScoped<AddColor>();
        services.AddScoped<AddVariant>();
        services.AddScoped<PublishProduct>();
        services.AddScoped<AdjustStock>();

        // Product imagery lives in the configured bucket (Supabase Storage in production).
        services.AddObjectStorage(configuration);
        services.AddScoped<UploadProductImage>();

        services.AddScoped<IDomainEventHandler<ReviewSubmitted>, ApplyReviewToProduct>();
        return services;
    }
}
