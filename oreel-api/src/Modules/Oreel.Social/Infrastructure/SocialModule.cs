using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Persistence;
using Oreel.Social.Application;

namespace Oreel.Social.Infrastructure;

public static class SocialModule
{
    public static IServiceCollection AddSocialModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<SocialDbContext>(configuration, SocialDbContext.Schema);

        services.AddScoped<EfSocialRepository>();
        services.AddScoped<IPickRepository>(sp => sp.GetRequiredService<EfSocialRepository>());
        services.AddScoped<IWishlistRepository>(sp => sp.GetRequiredService<EfSocialRepository>());
        services.AddScoped<ISocialUnitOfWork>(sp => sp.GetRequiredService<EfSocialRepository>());

        services.AddScoped<PickQueries>();
        services.AddScoped<CreatePick>();
        services.AddScoped<SavePick>();
        services.AddScoped<Wishlist>();
        return services;
    }
}
