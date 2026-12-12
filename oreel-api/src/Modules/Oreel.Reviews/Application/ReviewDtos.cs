using Oreel.Reviews.Domain;

namespace Oreel.Reviews.Application;

public sealed record ReviewAuthor(Guid UserId, string DisplayName);

public sealed record SubmitReviewCommand(int Rating, string? Title, string Body);

public sealed record ReviewDto(Guid Id, string Author, int Rating, string? Title, string Body, bool VerifiedPurchase, DateTimeOffset CreatedAt)
{
    public static ReviewDto From(Review review) =>
        new(review.Id, review.Author, review.Rating, review.Title, review.Body, review.VerifiedPurchase, review.CreatedAt);
}
