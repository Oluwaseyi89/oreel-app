using Oreel.Orders.Contracts;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Tests.Domain;

public class OrderTests
{
    private static readonly DateTimeOffset Now = OrderFactory.Now;

    [Fact]
    public void Placing_computes_usd_totals_and_the_local_charge()
    {
        var order = OrderFactory.Place(OrderFactory.Line(10000, 2), OrderFactory.Line(4550));

        Assert.Equal(24550, order.SubtotalCents);
        Assert.Equal(26050, order.TotalCents);
        Assert.Equal(26050L * 1550, order.ChargeTotalMinor);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.IsType<OrderPlaced>(Assert.Single(order.DomainEvents));
    }

    [Fact]
    public void Order_needs_lines()
    {
        var result = Order.Place(new NewOrder("OR1", Guid.CreateVersion7(), "a@b.co", OrderFactory.Lagos, [], 0, "USD", 1m,
            Oreel.Payments.Contracts.PaymentMethod.Card, Now));

        Assert.Equal("orders.order.empty", result.Error.Code);
    }

    [Fact]
    public void Happy_path_follows_the_state_machine()
    {
        var order = OrderFactory.Place();

        Assert.True(order.StartPayment(Now).IsSuccess);
        Assert.True(order.MarkPaid(Now).IsSuccess);
        Assert.True(order.StartFulfilment(Now).IsSuccess);
        Assert.True(order.Ship("DHL", "JD0001", Now).IsSuccess);
        Assert.True(order.Deliver(Now).IsSuccess);

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal("JD0001", order.TrackingNumber);
        Assert.Equal(
            [OrderStatus.Pending, OrderStatus.PaymentProcessing, OrderStatus.Paid, OrderStatus.Fulfilling, OrderStatus.Shipped, OrderStatus.Delivered],
            order.History.Select(h => h.Status));
    }

    [Fact]
    public void Each_transition_raises_a_status_event()
    {
        var order = OrderFactory.Place();
        order.ClearDomainEvents();

        order.StartPayment(Now);
        order.MarkPaid(Now);

        Assert.Equal(["PaymentProcessing", "Paid"], order.DomainEvents.Cast<OrderStatusChanged>().Select(e => e.Status));
    }

    [Fact]
    public void Cannot_ship_an_unpaid_order()
    {
        var result = OrderFactory.Place().Ship("DHL", "1", Now);

        Assert.Equal("orders.order.invalid_transition", result.Error.Code);
    }

    [Fact]
    public void Paid_orders_are_refunded_not_cancelled()
    {
        var order = OrderFactory.Place();
        order.StartPayment(Now);
        order.MarkPaid(Now);

        Assert.Equal("orders.order.invalid_transition", order.Cancel("changed mind", Now).Error.Code);
        Assert.True(order.Refund(Now).IsSuccess);
        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void Terminal_states_accept_no_further_transitions()
    {
        var order = OrderFactory.Place();
        order.Cancel("expired", Now);

        Assert.True(order.IsTerminal);
        Assert.Equal("orders.order.invalid_transition", order.StartPayment(Now).Error.Code);
    }

    [Fact]
    public void Repeating_the_current_transition_is_a_no_op()
    {
        var order = OrderFactory.Place();
        order.StartPayment(Now);
        order.MarkPaid(Now);
        order.ClearDomainEvents();

        Assert.True(order.MarkPaid(Now).IsSuccess);
        Assert.Empty(order.DomainEvents);
    }

    [Fact]
    public void Lines_are_returnable_for_their_department_window_after_delivery()
    {
        var hair = OrderFactory.Line(42000, returnDays: 14, department: "hair");
        var dress = OrderFactory.Line(32000, returnDays: 30);
        var order = OrderFactory.Place(hair, dress);
        order.StartPayment(Now);
        order.MarkPaid(Now);
        order.StartFulfilment(Now);
        order.Ship("DHL", "1", Now);

        Assert.Null(order.ReturnableUntil(order.Lines[0]));

        order.Deliver(Now);

        Assert.Equal(Now.AddDays(14), order.ReturnableUntil(order.Lines[0]));
        Assert.Equal(Now.AddDays(30), order.ReturnableUntil(order.Lines[1]));
    }

    [Fact]
    public void Shopper_may_cancel_only_before_payment_completes()
    {
        var order = OrderFactory.Place();
        Assert.True(order.CanBeCancelledByShopper);

        order.StartPayment(Now);
        Assert.True(order.CanBeCancelledByShopper);

        order.MarkPaid(Now);
        Assert.False(order.CanBeCancelledByShopper);
    }
}
