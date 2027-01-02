using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Common.Http;
using Oreel.Common.Paging;
using Oreel.Common.Security;
using Oreel.Orders.Application;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;

namespace Oreel.Orders.Api;

public sealed record SetCartLineRequest(int Quantity);

public sealed record CheckoutRequest(Guid CartId, ShippingAddress ShippingAddress, string Currency, PaymentMethod PaymentMethod);

public sealed record ShipRequest(string Carrier, string TrackingNumber);

public sealed record CancelRequest(string Reason);

public static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder api)
    {
        MapCarts(api);
        MapCheckoutAndOrders(api);
        MapAdmin(api);

        api.MapGet("/fx-rates", async (IFxRateRepository rates, CancellationToken ct) => TypedResults.Ok(await rates.ListAsync(ct)))
            .WithTags("Currency");
        return api;
    }

    private static void MapCarts(IEndpointRouteBuilder api)
    {
        var carts = api.MapGroup("/carts").WithTags("Bag");

        carts.MapPost(string.Empty, async (ICurrentUser user, CartService carts, CancellationToken ct) =>
        {
            var cart = await carts.CreateAsync(user.IdOrNull, ct);
            return TypedResults.Created($"{OreelApiRoutes.Prefix}/carts/{cart.Id}", cart);
        });

        carts.MapGet("/{cartId:guid}", async (Guid cartId, ICurrentUser user, CartService carts, CancellationToken ct) =>
            (await carts.GetAsync(cartId, user.IdOrNull, ct)).ToHttpResult(cart => TypedResults.Ok(cart)));

        carts.MapPut("/{cartId:guid}/lines/{variantId:guid}",
            async (Guid cartId, Guid variantId, SetCartLineRequest request, ICurrentUser user, CartService carts, CancellationToken ct) =>
                (await carts.SetLineAsync(cartId, user.IdOrNull, variantId, request.Quantity, ct)).ToHttpResult(cart => TypedResults.Ok(cart)));

        carts.MapDelete("/{cartId:guid}/lines/{variantId:guid}",
            async (Guid cartId, Guid variantId, ICurrentUser user, CartService carts, CancellationToken ct) =>
                (await carts.SetLineAsync(cartId, user.IdOrNull, variantId, 0, ct)).ToHttpResult(cart => TypedResults.Ok(cart)));

        carts.MapPost("/{cartId:guid}/claim", async (Guid cartId, ICurrentUser user, CartService carts, CancellationToken ct) =>
            (await carts.ClaimAsync(cartId, user.Id, ct)).ToHttpResult(cart => TypedResults.Ok(cart)))
            .RequireAuthorization();

        api.MapGet("/me/cart", async (ICurrentUser user, CartService carts, CancellationToken ct) =>
            TypedResults.Ok(await carts.MineAsync(user.Id, ct)))
            .WithTags("Bag")
            .RequireAuthorization();
    }

    private static void MapCheckoutAndOrders(IEndpointRouteBuilder api)
    {
        api.MapPost("/checkout", async (CheckoutRequest request, ICurrentUser user, PlaceOrder checkout, CancellationToken ct) =>
            (await checkout.HandleAsync(
                new CheckoutCustomer(user.Id, user.Email ?? string.Empty),
                new CheckoutCommand(request.CartId, request.ShippingAddress, request.Currency, request.PaymentMethod),
                ct)).ToHttpResult(result => TypedResults.Created($"{OreelApiRoutes.Prefix}/orders/{result.Order.Number}", result)))
            .WithTags("Checkout")
            .RequireAuthorization();

        var orders = api.MapGroup("/orders").WithTags("Orders").RequireAuthorization();

        orders.MapGet(string.Empty, async (int? page, int? pageSize, ICurrentUser user, OrderQueries queries, CancellationToken ct) =>
            TypedResults.Ok(await queries.ListForUserAsync(user.Id, PageRequest.Create(page, pageSize), ct)));

        orders.MapGet("/{number}", async (string number, ICurrentUser user, OrderQueries queries, CancellationToken ct) =>
            (await queries.GetForUserAsync(number, user.Id, ct)).ToHttpResult(order => TypedResults.Ok(order)));

        orders.MapPost("/{number}/cancel", async (string number, ICurrentUser user, OrderLifecycle lifecycle, CancellationToken ct) =>
            (await lifecycle.CancelByShopperAsync(number, user.Id, ct)).ToHttpResult(order => TypedResults.Ok(order)));
    }

    private static void MapAdmin(IEndpointRouteBuilder api)
    {
        var admin = api.MapGroup("/admin/orders").WithTags("Orders admin").RequireAuthorization(OreelPolicies.Admin);

        admin.MapGet(string.Empty, async (OrderStatus? status, int? page, int? pageSize, OrderQueries queries, CancellationToken ct) =>
            TypedResults.Ok(await queries.ListAllAsync(status, PageRequest.Create(page, pageSize), ct)));

        admin.MapGet("/{number}", async (string number, OrderQueries queries, CancellationToken ct) =>
            (await queries.GetAsync(number, ct)).ToHttpResult(order => TypedResults.Ok(order)));

        admin.MapPost("/{number}/fulfil", async (string number, OrderLifecycle lifecycle, CancellationToken ct) =>
            (await lifecycle.StartFulfilmentAsync(number, ct)).ToHttpResult(order => TypedResults.Ok(order)));

        admin.MapPost("/{number}/ship", async (string number, ShipRequest request, OrderLifecycle lifecycle, CancellationToken ct) =>
            (await lifecycle.ShipAsync(number, request.Carrier, request.TrackingNumber, ct)).ToHttpResult(order => TypedResults.Ok(order)));

        admin.MapPost("/{number}/deliver", async (string number, OrderLifecycle lifecycle, CancellationToken ct) =>
            (await lifecycle.DeliverAsync(number, ct)).ToHttpResult(order => TypedResults.Ok(order)));

        admin.MapPost("/{number}/cancel", async (string number, CancelRequest request, OrderLifecycle lifecycle, CancellationToken ct) =>
            (await lifecycle.CancelByAdminAsync(number, request.Reason, ct)).ToHttpResult(order => TypedResults.Ok(order)));

        admin.MapPost("/{number}/refund", async (string number, OrderLifecycle lifecycle, CancellationToken ct) =>
            (await lifecycle.RefundAsync(number, ct)).ToHttpResult(order => TypedResults.Ok(order)));
    }
}
