using Oreel.SharedKernel;

namespace Oreel.Reviews.Domain;

public static class ReviewErrors
{
    public static readonly Error RatingInvalid = Error.Validation("reviews.rating_invalid", "Rating must be between 1 and 5.");
    public static readonly Error BodyInvalid = Error.Validation("reviews.body_invalid", $"Reviews need between {Review.MinBodyLength} and {Review.MaxBodyLength} characters.");
    public static readonly Error TitleInvalid = Error.Validation("reviews.title_invalid", $"Titles can be up to {Review.MaxTitleLength} characters.");
    public static readonly Error PurchaseRequired = Error.Forbidden("reviews.purchase_required", "Only shoppers who received this product can review it.");
    public static readonly Error AlreadyReviewed = Error.Conflict("reviews.already_reviewed", "You have already reviewed this product.");

    public static Error ProductNotFound(string slug) => Error.NotFound("reviews.product_not_found", $"Product '{slug}' was not found.");
}
