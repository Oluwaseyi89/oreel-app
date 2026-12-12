using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;

namespace Oreel.Orders.Tests.Domain;

internal static class OrderFactory
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    public static readonly ShippingAddress Lagos = new("Ada Obi", "+2348000000000", "12 Admiralty Way", null, "Lekki", "Lagos", "106104", "NG");

    public static OrderLine Line(long unitCents = 10000, int quantity = 1, int returnDays = 30, string department = "fashion") =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), "slip-dress", "Slip dress", "Maison", "SLIP-M", "Champagne", "M",
            quantity, unitCents, department, returnDays, IsHazmat: false, "dress", "#C94F7C");

    public static Order Place(params OrderLine[] lines) =>
        Order.Place(new NewOrder(
            "OR7K3M9QXT",
            Guid.CreateVersion7(),
            "ada@oreel.test",
            Lagos,
            lines.Length == 0 ? [Line()] : lines,
            ShippingCents: 1500,
            Currency: "NGN",
            FxRate: 1550m,
            PaymentMethod.Card,
            Now)).Value;
}
