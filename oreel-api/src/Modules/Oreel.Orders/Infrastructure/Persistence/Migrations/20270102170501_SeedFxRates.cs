using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oreel.Orders.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Starting exchange rates (units per 1 USD), matching the web app's defaults so checkout works
    /// before the first FX sync runs. The worker's SyncFxRatesJob keeps them current.
    /// </summary>
    public partial class SeedFxRates : Migration
    {
        private static readonly DateTimeOffset SeededAt = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

        private static readonly (string Currency, decimal Rate)[] Rates =
        [
            ("USD", 1m),
            ("NGN", 1550m),
            ("EUR", 0.92m),
            ("GBP", 0.79m),
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (currency, rate) in Rates)
            {
                migrationBuilder.InsertData(
                    schema: "oreel_orders",
                    table: "fx_rates",
                    columns: ["currency", "rate_per_usd", "updated_at"],
                    values: [currency, rate, SeededAt]);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (currency, _) in Rates)
            {
                migrationBuilder.DeleteData(schema: "oreel_orders", table: "fx_rates", keyColumn: "currency", keyValue: currency);
            }
        }
    }
}
