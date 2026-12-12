using Microsoft.Extensions.Options;
using Oreel.Orders.Application;

namespace Oreel.Orders.Infrastructure;

public sealed class FxOptions
{
    public const string Section = "Fx";

    /// <summary>Units per 1 USD, e.g. { "NGN": 1550 }. Replace the source with a market-data client in production.</summary>
    public Dictionary<string, decimal> Rates { get; set; } = [];
}

internal sealed class ConfiguredFxRateSource(IOptionsMonitor<FxOptions> options) : IFxRateSource
{
    public Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, decimal>>(options.CurrentValue.Rates);
}
