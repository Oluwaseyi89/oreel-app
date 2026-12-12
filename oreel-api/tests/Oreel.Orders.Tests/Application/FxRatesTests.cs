using Oreel.Orders.Application;

namespace Oreel.Orders.Tests.Application;

public class FxRatesTests
{
    private sealed class StubSource(Dictionary<string, decimal> rates) : IFxRateSource
    {
        public Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, decimal>>(rates);
    }

    [Fact]
    public async Task Sync_stores_supported_positive_rates_only()
    {
        var h = new OrdersHarness();
        var sync = new SyncFxRates(new StubSource(new() { ["NGN"] = 1600m, ["EUR"] = 0m, ["JPY"] = 150m }), h.Store, h.Store, h.Clock);

        var updated = await sync.HandleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, updated);
        Assert.Equal(1600m, h.Store.Rates["NGN"]);
        Assert.Equal(0.92m, h.Store.Rates["EUR"]);
        Assert.False(h.Store.Rates.ContainsKey("JPY"));
    }
}
