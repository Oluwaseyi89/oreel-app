using Oreel.Catalog.Api;
using Oreel.Catalog.Infrastructure;
using Oreel.Identity.Api;
using Oreel.Identity.Infrastructure;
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
            .AddSocialModule(configuration);

    public static IEndpointRouteBuilder MapOreelModules(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        api.MapIdentityEndpoints();
        api.MapCatalogEndpoints();
        api.MapSocialEndpoints();
        return app;
    }
}
