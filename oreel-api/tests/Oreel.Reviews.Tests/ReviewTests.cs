using Oreel.Reviews.Contracts;
using Oreel.Reviews.Domain;

namespace Oreel.Reviews.Tests;

public class ReviewTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private static NewReview Valid(int rating = 5, string body = "Smells like a summer evening in Lagos.") =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), "Ada O.", rating, "Love it", body, Now);

    [Fact]
    public void Submitting_raises_review_submitted()
    {
        var review = Review.Submit(Valid(4)).Value;

        var evt = Assert.IsType<ReviewSubmitted>(Assert.Single(review.DomainEvents));
        Assert.Equal(review.ProductId, evt.ProductId);
        Assert.Equal(4, evt.Rating);
        Assert.Equal(Now, review.CreatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_must_be_one_to_five(int rating)
    {
        Assert.Equal("reviews.rating_invalid", Review.Submit(Valid(rating)).Error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Too short")]
    public void Body_needs_some_substance(string body)
    {
        Assert.Equal("reviews.body_invalid", Review.Submit(Valid(body: body)).Error.Code);
    }

    [Fact]
    public void Text_is_trimmed()
    {
        var review = Review.Submit(Valid(body: "   Long-lasting and soft on the skin.   ")).Value;

        Assert.Equal("Long-lasting and soft on the skin.", review.Body);
    }
}
