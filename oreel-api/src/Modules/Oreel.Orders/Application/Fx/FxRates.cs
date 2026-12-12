using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

public sealed record FxRateDto(string Currency, decimal RatePerUsd, DateTimeOffset UpdatedAt);

public interface IFxRateRepository
{
    Task<decimal?> GetRateAsync(string currency, CancellationToken cancellationToken);

    Task<IReadOnlyList<FxRateDto>> ListAsync(CancellationToken cancellationToken);

    Task UpsertAsync(string currency, decimal rate, DateTimeOffset at, CancellationToken cancellationToken);
}

/// <summary>Where fresh exchange rates come from (configuration today, a market data API later).</summary>
public interface IFxRateSource
{
    /// <summary>Units of each currency per 1 USD.</summary>
    Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(CancellationToken cancellationToken);
}

/// <summary>Refreshes stored rates. USD is the base and always 1.</summary>
public sealed class SyncFxRates(IFxRateSource source, IFxRateRepository rates, IOrdersUnitOfWork unitOfWork, IClock clock)
{
    /// <returns>How many rates were updated.</returns>
    public async Task<int> HandleAsync(CancellationToken cancellationToken)
    {
        var fresh = await source.GetRatesAsync(cancellationToken);
        var updated = 0;
        foreach (var (code, rate) in fresh)
        {
            if (!Currencies.IsSupported(code) || Currencies.Normalize(code) == Currencies.Base || rate <= 0)
            {
                continue;
            }

            await rates.UpsertAsync(Currencies.Normalize(code), rate, clock.UtcNow, cancellationToken);
            updated++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return updated;
    }
}
