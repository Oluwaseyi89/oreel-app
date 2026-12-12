using Oreel.Catalog.Contracts;
using Oreel.Orders.Contracts;
using Oreel.Reviews.Application;
using Oreel.Reviews.Domain;
using Oreel.SharedKernel;

namespace Oreel.Reviews.Tests;

internal sealed class FakeCatalog : ICatalogLookup
{
    public List<ProductSummary> Products { get; } = [];

    public ProductSummary Add(string slug)
    {
        var product = new ProductSummary(Guid.CreateVersion7(), slug, slug, "Brand", 1000, "perfume", "#D9A441");
        Products.Add(product);
        return product;
    }

    public Task<IReadOnlyList<VariantSnapshot>> GetVariantsAsync(IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VariantSnapshot>>([]);

    public Task<IReadOnlyList<ProductSummary>> GetProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductSummary>>(Products.Where(p => productIds.Contains(p.ProductId)).ToList());

    public Task<ProductSummary?> FindProductAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(Products.FirstOrDefault(p => p.Slug == slug));
}

internal sealed class FakePurchases : IPurchaseVerifier
{
    public HashSet<(Guid UserId, Guid ProductId)> Received { get; } = [];

    public Task<bool> HasReceivedAsync(Guid userId, Guid productId, CancellationToken cancellationToken) =>
        Task.FromResult(Received.Contains((userId, productId)));
}

internal sealed class InMemoryReviewStore : IReviewRepository, IReviewsUnitOfWork
{
    public List<Review> Reviews { get; } = [];

    public Task<bool> ExistsAsync(Guid productId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Reviews.Any(r => r.ProductId == productId && r.UserId == userId));

    public Task<(IReadOnlyList<Review> Items, int Total)> ListForProductAsync(Guid productId, int skip, int take, CancellationToken cancellationToken)
    {
        var matches = Reviews.Where(r => r.ProductId == productId).OrderByDescending(r => r.CreatedAt).ToList();
        return Task.FromResult<(IReadOnlyList<Review>, int)>((matches.Skip(skip).Take(take).ToList(), matches.Count));
    }

    public void Add(Review review) => Reviews.Add(review);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class ReviewsHarness
{
    public FakeCatalog Catalog { get; } = new();
    public FakePurchases Purchases { get; } = new();
    public InMemoryReviewStore Store { get; } = new();

    public SubmitReview Submit => new(Store, Store, Catalog, Purchases, new SystemClock());

    public ReviewQueries Queries => new(Store, Catalog);
}
