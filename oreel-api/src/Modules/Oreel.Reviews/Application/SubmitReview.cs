using Oreel.Catalog.Contracts;
using Oreel.Orders.Contracts;
using Oreel.Reviews.Domain;
using Oreel.SharedKernel;

namespace Oreel.Reviews.Application;

/// <summary>Records a review from a shopper who has received the product.</summary>
public sealed class SubmitReview(
    IReviewRepository reviews,
    IReviewsUnitOfWork unitOfWork,
    ICatalogLookup catalog,
    IPurchaseVerifier purchases,
    IClock clock)
{
    public async Task<Result<ReviewDto>> HandleAsync(ReviewAuthor author, string productSlug, SubmitReviewCommand command, CancellationToken cancellationToken)
    {
        var product = await catalog.FindProductAsync(productSlug, cancellationToken);
        if (product is null)
        {
            return ReviewErrors.ProductNotFound(productSlug);
        }

        if (!await purchases.HasReceivedAsync(author.UserId, product.ProductId, cancellationToken))
        {
            return ReviewErrors.PurchaseRequired;
        }

        if (await reviews.ExistsAsync(product.ProductId, author.UserId, cancellationToken))
        {
            return ReviewErrors.AlreadyReviewed;
        }

        var review = Review.Submit(new NewReview(product.ProductId, author.UserId, PublicName(author.DisplayName),
            command.Rating, command.Title, command.Body, clock.UtcNow));
        if (review.IsFailure)
        {
            return review.Error;
        }

        reviews.Add(review.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ReviewDto.From(review.Value);
    }

    /// <summary>"Ada Obi" becomes "Ada O.", so reviews never show a shopper's full name.</summary>
    internal static string PublicName(string displayName)
    {
        var parts = displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => "Oreel shopper",
            1 => parts[0],
            _ => $"{parts[0]} {char.ToUpperInvariant(parts[^1][0])}.",
        };
    }
}
