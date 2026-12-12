using Oreel.Catalog.Contracts;
using Oreel.SharedKernel;
using Oreel.Social.Domain;

namespace Oreel.Social.Application;

/// <summary>A shopper's saved products. Adding and removing are idempotent.</summary>
public sealed class Wishlist(IWishlistRepository wishlist, ISocialUnitOfWork unitOfWork, ICatalogLookup catalog)
{
    public async Task<IReadOnlyList<ProductSummary>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var items = await wishlist.ListAsync(userId, cancellationToken);
        var products = (await catalog.GetProductsAsync(items.Select(i => i.ProductId).ToList(), cancellationToken))
            .ToDictionary(p => p.ProductId);
        return items.Where(i => products.ContainsKey(i.ProductId)).Select(i => products[i.ProductId]).ToList();
    }

    public async Task<Result> AddAsync(Guid userId, string productSlug, CancellationToken cancellationToken)
    {
        var product = await catalog.FindProductAsync(productSlug, cancellationToken);
        if (product is null)
        {
            return SocialErrors.ProductNotFound(productSlug);
        }

        if (await wishlist.FindAsync(userId, product.ProductId, cancellationToken) is null)
        {
            wishlist.Add(new WishlistItem(userId, product.ProductId));
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> RemoveAsync(Guid userId, string productSlug, CancellationToken cancellationToken)
    {
        var product = await catalog.FindProductAsync(productSlug, cancellationToken);
        if (product is null)
        {
            return SocialErrors.ProductNotFound(productSlug);
        }

        if (await wishlist.FindAsync(userId, product.ProductId, cancellationToken) is { } item)
        {
            wishlist.Remove(item);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
