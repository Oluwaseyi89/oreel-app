using Oreel.Reviews.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Reviews.Domain;

public sealed record NewReview(Guid ProductId, Guid UserId, string Author, int Rating, string? Title, string Body, DateTimeOffset At);

/// <summary>A shopper's verdict on a product. One per shopper per product; submitted reviews are immutable.</summary>
public sealed class Review : AggregateRoot
{
    public const int MinBodyLength = 10;
    public const int MaxBodyLength = 2000;
    public const int MaxTitleLength = 120;

    private Review() { }

    public Guid ProductId { get; private set; }
    public Guid UserId { get; private set; }

    /// <summary>Public display name, e.g. "Ada O.": never the shopper's full name.</summary>
    public string Author { get; private set; } = null!;

    public int Rating { get; private set; }
    public string? Title { get; private set; }
    public string Body { get; private set; } = null!;
    public bool VerifiedPurchase { get; private set; }

    public static Result<Review> Submit(NewReview review)
    {
        if (review.Rating is < 1 or > 5)
        {
            return ReviewErrors.RatingInvalid;
        }

        var body = review.Body?.Trim() ?? string.Empty;
        if (body.Length is < MinBodyLength or > MaxBodyLength)
        {
            return ReviewErrors.BodyInvalid;
        }

        var title = string.IsNullOrWhiteSpace(review.Title) ? null : review.Title.Trim();
        if (title?.Length > MaxTitleLength)
        {
            return ReviewErrors.TitleInvalid;
        }

        var created = new Review
        {
            ProductId = review.ProductId,
            UserId = review.UserId,
            Author = review.Author,
            Rating = review.Rating,
            Title = title,
            Body = body,
            VerifiedPurchase = true,
            CreatedAt = review.At,
        };
        created.Raise(new ReviewSubmitted(created.Id, created.ProductId, created.Rating));
        return created;
    }
}
