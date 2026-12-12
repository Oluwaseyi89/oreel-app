using Oreel.Catalog.Contracts;
using Oreel.Orders.Domain;
using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

/// <summary>Bag operations for guests (anonymous cart id) and signed-in shoppers.</summary>
public sealed class CartService(ICartRepository carts, IOrdersUnitOfWork unitOfWork, CartViewBuilder views, ICatalogLookup catalog)
{
    public async Task<CartDto> CreateAsync(Guid? ownerId, CancellationToken cancellationToken)
    {
        if (ownerId is { } owner)
        {
            return await MineAsync(owner, cancellationToken);
        }

        var cart = Cart.Create(null);
        carts.Add(cart);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await views.BuildAsync(cart, cancellationToken);
    }

    /// <summary>The shopper's own cart, created on first use.</summary>
    public async Task<CartDto> MineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cart = await carts.FindByOwnerAsync(userId, cancellationToken);
        if (cart is null)
        {
            cart = Cart.Create(userId);
            carts.Add(cart);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await views.BuildAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> GetAsync(Guid cartId, Guid? userId, CancellationToken cancellationToken)
    {
        var cart = await FindAccessibleAsync(cartId, userId, cancellationToken);
        return cart is null ? OrdersErrors.CartNotFound : await views.BuildAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> SetLineAsync(Guid cartId, Guid? userId, Guid variantId, int quantity, CancellationToken cancellationToken)
    {
        var cart = await FindAccessibleAsync(cartId, userId, cancellationToken);
        if (cart is null)
        {
            return OrdersErrors.CartNotFound;
        }

        if (quantity > 0)
        {
            var variant = (await catalog.GetVariantsAsync([variantId], cancellationToken)).FirstOrDefault();
            if (variant is not { IsPurchasable: true })
            {
                return OrdersErrors.VariantUnavailable(variant?.ProductName ?? "That item");
            }
        }

        var result = cart.SetQuantity(variantId, quantity);
        if (result.IsFailure)
        {
            return result.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await views.BuildAsync(cart, cancellationToken);
    }

    /// <summary>On sign-in: fold a guest cart into the shopper's cart, or adopt it if they have none.</summary>
    public async Task<Result<CartDto>> ClaimAsync(Guid cartId, Guid userId, CancellationToken cancellationToken)
    {
        var guest = await FindAccessibleAsync(cartId, userId, cancellationToken);
        if (guest is null)
        {
            return OrdersErrors.CartNotFound;
        }

        if (guest.OwnerId == userId)
        {
            return await views.BuildAsync(guest, cancellationToken);
        }

        var mine = await carts.FindByOwnerAsync(userId, cancellationToken);
        if (mine is null)
        {
            guest.AssignTo(userId);
            mine = guest;
        }
        else
        {
            mine.MergeFrom(guest);
            carts.Remove(guest);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await views.BuildAsync(mine, cancellationToken);
    }

    private async Task<Cart?> FindAccessibleAsync(Guid cartId, Guid? userId, CancellationToken cancellationToken)
    {
        var cart = await carts.FindAsync(cartId, cancellationToken);
        return cart is not null && cart.IsAccessibleBy(userId) ? cart : null;
    }
}
