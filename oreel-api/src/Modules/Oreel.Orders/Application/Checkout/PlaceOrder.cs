using Oreel.Catalog.Contracts;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

public sealed record CheckoutCustomer(Guid UserId, string Email);

public sealed record CheckoutCommand(Guid CartId, ShippingAddress ShippingAddress, string Currency, PaymentMethod PaymentMethod);

public sealed record CheckoutResult(OrderDto Order, PaymentSession Payment);

/// <summary>
/// Turns a bag into an order: validate, snapshot prices, reserve stock, persist, then start payment.
/// Stock is reserved before anything is saved so a sold-out item leaves no trace.
/// </summary>
public sealed class PlaceOrder(
    ICartRepository carts,
    IOrderRepository orders,
    IFxRateRepository rates,
    IOrdersUnitOfWork unitOfWork,
    ICatalogLookup catalog,
    IInventory inventory,
    IPaymentService payments,
    IShippingRates shipping,
    IShippingRestrictions restrictions,
    IOrderNumberGenerator numbers,
    IClock clock)
{
    public async Task<Result<CheckoutResult>> HandleAsync(CheckoutCustomer customer, CheckoutCommand command, CancellationToken cancellationToken)
    {
        var address = command.ShippingAddress.Validate();
        if (address.IsFailure)
        {
            return address.Error;
        }

        var currency = Currencies.IsSupported(command.Currency) ? Currencies.Normalize(command.Currency) : null;
        var rate = currency is null ? null : await rates.GetRateAsync(currency, cancellationToken);
        if (rate is null)
        {
            return OrdersErrors.CurrencyUnsupported;
        }

        var cart = await carts.FindAsync(command.CartId, cancellationToken);
        if (cart is null || !cart.IsAccessibleBy(customer.UserId))
        {
            return OrdersErrors.CartNotFound;
        }

        if (cart.Lines.Count == 0)
        {
            return OrdersErrors.CartEmpty;
        }

        var lines = await SnapshotLinesAsync(cart, cancellationToken);
        if (lines.IsFailure)
        {
            return lines.Error;
        }

        if (lines.Value.Any(l => l.IsHazmat) && !restrictions.CanShipHazmatTo(command.ShippingAddress.Country))
        {
            return OrdersErrors.HazmatRestricted(command.ShippingAddress.Country);
        }

        var subtotal = lines.Value.Sum(l => l.LineTotalCents);
        var placed = Order.Place(new NewOrder(numbers.Next(), customer.UserId, customer.Email, command.ShippingAddress, lines.Value,
            shipping.Quote(subtotal).ShippingCents, currency!, rate.Value, command.PaymentMethod, clock.UtcNow));
        if (placed.IsFailure)
        {
            return placed.Error;
        }

        var order = placed.Value;
        var reserved = await inventory.ReserveAsync(order.Id, order.Lines.Select(l => new StockRequest(l.VariantId, l.Quantity)).ToList(), cancellationToken);
        if (reserved.IsFailure)
        {
            return reserved.Error;
        }

        try
        {
            orders.Add(order);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await inventory.ReleaseAsync(order.Id, CancellationToken.None);
            throw;
        }

        var payment = await payments.StartAsync(
            new PaymentRequest(order.Id, order.Number, order.Email, order.ChargeTotalMinor, order.Currency, order.PaymentMethod), cancellationToken);
        if (payment.IsFailure)
        {
            order.Cancel("Payment could not be started", clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await inventory.ReleaseAsync(order.Id, cancellationToken);
            return payment.Error;
        }

        order.StartPayment(clock.UtcNow);
        cart.Clear();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CheckoutResult(order.ToDto(), payment.Value);
    }

    private async Task<Result<IReadOnlyList<OrderLine>>> SnapshotLinesAsync(Cart cart, CancellationToken cancellationToken)
    {
        var snapshots = (await catalog.GetVariantsAsync(cart.Lines.Select(l => l.VariantId).ToList(), cancellationToken))
            .ToDictionary(s => s.VariantId);

        var lines = new List<OrderLine>();
        foreach (var line in cart.Lines)
        {
            if (!snapshots.TryGetValue(line.VariantId, out var s) || !s.IsPurchasable)
            {
                return OrdersErrors.VariantUnavailable(s?.ProductName ?? "An item in your bag");
            }

            lines.Add(new OrderLine(s.VariantId, s.ProductId, s.ProductSlug, s.ProductName, s.Brand, s.Sku, s.Color, s.Size,
                line.Quantity, s.PriceCents, s.Department, s.ReturnWindowDays, s.IsHazmat, s.Silhouette, s.Tone));
        }

        return lines;
    }
}
