using Oreel.Catalog.Application;
using Oreel.Reviews.Contracts;

namespace Oreel.Catalog.Tests.Application;

public class ApplyReviewToProductTests
{
    [Fact]
    public async Task Review_updates_the_product_rating_summary()
    {
        var store = new InMemoryCatalogStore();
        var product = Catalog.Perfume3Sizes();
        store.Add(product);

        await new ApplyReviewToProduct(store, store)
            .HandleAsync(new ReviewSubmitted(Guid.CreateVersion7(), product.Id, 4), TestContext.Current.CancellationToken);

        Assert.Equal(1, product.ReviewCount);
        Assert.Equal(4m, product.Rating);
        Assert.Equal(1, store.Saves);
    }

    [Fact]
    public async Task Review_for_unknown_product_is_ignored()
    {
        var store = new InMemoryCatalogStore();

        await new ApplyReviewToProduct(store, store)
            .HandleAsync(new ReviewSubmitted(Guid.CreateVersion7(), Guid.CreateVersion7(), 4), TestContext.Current.CancellationToken);

        Assert.Equal(0, store.Saves);
    }
}
