using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Persistence;
using Oreel.Reviews.Application;

namespace Oreel.Reviews.Infrastructure;

public static class ReviewsModule
{
    public static IServiceCollection AddReviewsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ReviewsDbContext>(configuration, ReviewsDbContext.Schema);

        services.AddScoped<EfReviewsRepository>();
        services.AddScoped<IReviewRepository>(sp => sp.GetRequiredService<EfReviewsRepository>());
        services.AddScoped<IReviewsUnitOfWork>(sp => sp.GetRequiredService<EfReviewsRepository>());

        services.AddScoped<SubmitReview>();
        services.AddScoped<ReviewQueries>();
        return services;
    }
}
