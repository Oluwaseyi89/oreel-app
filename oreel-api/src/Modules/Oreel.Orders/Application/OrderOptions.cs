namespace Oreel.Orders.Application;

public sealed class OrderOptions
{
    public const string Section = "Orders";

    /// <summary>How long stock stays reserved for an order awaiting payment.</summary>
    public int PaymentWindowMinutes { get; set; } = 30;
}
