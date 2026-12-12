namespace Oreel.Orders.Infrastructure;

/// <summary>Stored exchange rate: units of <see cref="Currency"/> per 1 USD.</summary>
internal sealed class FxRateRecord
{
    public string Currency { get; set; } = null!;
    public decimal RatePerUsd { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
