using Oreel.SharedKernel;

namespace Oreel.Orders.Domain;

public static class OrdersErrors
{
    public static readonly Error QuantityInvalid = Error.Validation("orders.cart.quantity_invalid", $"Choose between 0 and {Cart.MaxQuantityPerLine}.");
    public static readonly Error CartFull = Error.Validation("orders.cart.full", $"A bag holds up to {Cart.MaxLines} different items.");
    public static readonly Error CartEmpty = Error.Validation("orders.cart.empty", "Your bag is empty.");
    public static readonly Error CartNotFound = Error.NotFound("orders.cart.not_found", "That bag no longer exists.");
    public static readonly Error OrderEmpty = Error.Validation("orders.order.empty", "An order needs at least one item.");
    public static readonly Error CurrencyUnsupported = Error.Validation("orders.currency_unsupported", "Choose USD, NGN, EUR or GBP.");
    public static readonly Error CannotCancel = Error.Conflict("orders.order.cannot_cancel", "This order can no longer be cancelled; request a return instead.");

    public static Error AddressInvalid(string detail) => Error.Validation("orders.address.invalid", detail);

    public static Error InvalidTransition(OrderStatus from, OrderStatus to) =>
        Error.Conflict("orders.order.invalid_transition", $"An order that is {from} cannot become {to}.");

    public static Error VariantUnavailable(string name) => Error.Conflict("orders.cart.item_unavailable", $"{name} is no longer available.");

    public static Error HazmatRestricted(string country) =>
        Error.Validation("orders.shipping.hazmat_restricted", $"Fragrance cannot ship to {country}. Remove it to continue.");

    public static Error OrderNotFound(string number) => Error.NotFound("orders.order.not_found", $"No order '{number}'.");
}
