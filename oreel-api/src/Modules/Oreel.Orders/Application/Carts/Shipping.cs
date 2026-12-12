using Microsoft.Extensions.Options;

namespace Oreel.Orders.Application;

public sealed record ShippingQuote(long ShippingCents, long FreeOverCents, long FreeShippingRemainingCents);

public interface IShippingRates
{
    ShippingQuote Quote(long subtotalCents);
}

public interface IShippingRestrictions
{
    /// <summary>Perfume is a flammable liquid: carriers accept it only for some destinations.</summary>
    bool CanShipHazmatTo(string country);
}

public sealed class ShippingOptions
{
    public const string Section = "Orders:Shipping";

    public long FlatRateCents { get; set; } = 1500;
    public long FreeOverCents { get; set; } = 50000;
    public List<string> HazmatCountries { get; set; } = ["NG"];
}

/// <summary>Flat rate with a free-shipping threshold, matching the web app's bag.</summary>
public sealed class ConfiguredShippingPolicy(IOptions<ShippingOptions> options) : IShippingRates, IShippingRestrictions
{
    public ShippingQuote Quote(long subtotalCents)
    {
        var settings = options.Value;
        var free = subtotalCents == 0 || subtotalCents >= settings.FreeOverCents;
        return new ShippingQuote(
            free ? 0 : settings.FlatRateCents,
            settings.FreeOverCents,
            Math.Max(0, settings.FreeOverCents - subtotalCents));
    }

    public bool CanShipHazmatTo(string country) =>
        options.Value.HazmatCountries.Contains(country, StringComparer.OrdinalIgnoreCase);
}
