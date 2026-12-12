using Oreel.Common.Paging;
using Oreel.Reviews.Application;

namespace Oreel.Reviews.Tests;

public class SubmitReviewTests
{
    private readonly ReviewsHarness _h = new();
    private readonly ReviewAuthor _ada = new(Guid.CreateVersion7(), "Ada Obi");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static SubmitReviewCommand Command(int rating = 5) => new(rating, "Gorgeous", "The dry-down is warm and lasts all day.");

    [Fact]
    public async Task A_shopper_who_received_the_product_can_review_it()
    {
        var product = _h.Catalog.Add("amber-oud");
        _h.Purchases.Received.Add((_ada.UserId, product.ProductId));

        var review = (await _h.Submit.HandleAsync(_ada, "amber-oud", Command(4), Ct)).Value;

        Assert.Equal(4, review.Rating);
        Assert.Equal("Ada O.", review.Author);
        Assert.True(review.VerifiedPurchase);
        Assert.Single(_h.Store.Reviews);
    }

    [Fact]
    public async Task Shoppers_must_have_received_the_product()
    {
        _h.Catalog.Add("amber-oud");

        var result = await _h.Submit.HandleAsync(_ada, "amber-oud", Command(), Ct);

        Assert.Equal("reviews.purchase_required", result.Error.Code);
    }

    [Fact]
    public async Task One_review_per_shopper_per_product()
    {
        var product = _h.Catalog.Add("amber-oud");
        _h.Purchases.Received.Add((_ada.UserId, product.ProductId));
        await _h.Submit.HandleAsync(_ada, "amber-oud", Command(), Ct);

        var again = await _h.Submit.HandleAsync(_ada, "amber-oud", Command(1), Ct);

        Assert.Equal("reviews.already_reviewed", again.Error.Code);
    }

    [Fact]
    public async Task Unknown_products_are_not_found()
    {
        Assert.Equal("reviews.product_not_found", (await _h.Submit.HandleAsync(_ada, "nope", Command(), Ct)).Error.Code);
    }

    [Fact]
    public async Task Reviews_are_listed_newest_first()
    {
        var product = _h.Catalog.Add("amber-oud");
        foreach (var name in new[] { "Ada Obi", "Bisi Ade" })
        {
            var author = new ReviewAuthor(Guid.CreateVersion7(), name);
            _h.Purchases.Received.Add((author.UserId, product.ProductId));
            await _h.Submit.HandleAsync(author, "amber-oud", Command(), Ct);
            Thread.Sleep(2);
        }

        var page = (await _h.Queries.ListAsync("amber-oud", PageRequest.Create(1, 10), Ct)).Value;

        Assert.Equal(2, page.TotalCount);
        Assert.Equal("Bisi A.", page.Items[0].Author);
    }
}
