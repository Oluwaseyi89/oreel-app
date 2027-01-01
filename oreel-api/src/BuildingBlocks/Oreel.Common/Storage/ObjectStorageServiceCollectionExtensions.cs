using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Oreel.Common.Storage;

public static class ObjectStorageServiceCollectionExtensions
{
    public const string ProviderSetting = "Storage:Provider";

    /// <summary>
    /// Registers <see cref="IObjectStorage"/> for the configured <c>Storage:Provider</c>: "Supabase", or
    /// nothing, in which case uploads report that storage is unavailable.
    /// </summary>
    public static IServiceCollection AddObjectStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration[ProviderSetting];
        if (string.IsNullOrWhiteSpace(provider) || provider.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            services.TryAddSingleton<IObjectStorage, UnavailableObjectStorage>();
            return services;
        }

        if (!provider.Equals("Supabase", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unknown {ProviderSetting} '{provider}'. Use 'Supabase', or leave it empty to disable uploads.");
        }

        services.AddOptions<SupabaseStorageOptions>().Bind(configuration.GetSection(SupabaseStorageOptions.Section)).ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<SupabaseStorageOptions>, SupabaseStorageOptionsValidator>());
        services.AddHttpClient<IObjectStorage, SupabaseObjectStorage>();
        return services;
    }
}
