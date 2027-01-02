using Asp.Versioning;
using Oreel.Catalog.Api;
using Oreel.Catalog.Infrastructure;
using Oreel.Common.Http;
using Oreel.Identity.Api;
using Oreel.Identity.Infrastructure;
using Oreel.Notifications.Api;
using Oreel.Notifications.Infrastructure;
using Oreel.Orders.Api;
using Oreel.Orders.Infrastructure;
using Oreel.Payments.Api;
using Oreel.Payments.Infrastructure;
using Oreel.Reviews.Api;
using Oreel.Reviews.Infrastructure;
using Oreel.Social.Api;
using Oreel.Social.Infrastructure;

namespace Oreel.Api.ModuleRegistration;

/// <summary>Composition root: the only place that knows every module.</summary>
public static class OreelModules
{
    public static IServiceCollection AddOreelModules(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddIdentityModule(configuration)
            .AddOreelAuthentication()
            .AddCatalogModule(configuration)
            .AddSocialModule(configuration)
            .AddOrdersModule(configuration)
            .AddPaymentsModule(configuration)
            .AddReviewsModule(configuration)
            .AddNotificationsModule(configuration);

    public static IEndpointRouteBuilder MapOreelModules(this IEndpointRouteBuilder app)
    {
        var versions = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(OreelApiRoutes.CurrentMajorVersion, 0))
            .ReportApiVersions()
            .Build();
        var api = app.MapGroup(OreelApiRoutes.Template).WithApiVersionSet(versions);
        api.MapIdentityEndpoints();
        api.MapCatalogEndpoints();
        api.MapSocialEndpoints();
        api.MapOrdersEndpoints();
        api.MapPaymentsEndpoints();
        api.MapReviewsEndpoints();
        api.MapNotificationsEndpoints();
        return app;
    }
}
