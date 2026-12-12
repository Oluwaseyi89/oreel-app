using Oreel.EventBus;
using Oreel.Reviews.Contracts;

namespace Oreel.Catalog.Application;

/// <summary>Keeps the product's rating summary in step with the Reviews module.</summary>
public sealed class ApplyReviewToProduct(IProductRepository products, ICatalogUnitOfWork unitOfWork)
    : IDomainEventHandler<ReviewSubmitted>
{
    public async Task HandleAsync(ReviewSubmitted domainEvent, CancellationToken cancellationToken)
    {
        var product = await products.FindByIdAsync(domainEvent.ProductId, cancellationToken);
        if (product is null || product.ApplyReview(domainEvent.Rating).IsFailure)
        {
            return;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
