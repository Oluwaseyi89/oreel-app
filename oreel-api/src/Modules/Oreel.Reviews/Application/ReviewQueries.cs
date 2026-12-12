using Oreel.Catalog.Contracts;
using Oreel.Common.Paging;
using Oreel.Reviews.Domain;
using Oreel.SharedKernel;

namespace Oreel.Reviews.Application;

public sealed class ReviewQueries(IReviewRepository reviews, ICatalogLookup catalog)
{
    public async Task<Result<PagedResult<ReviewDto>>> ListAsync(string productSlug, PageRequest page, CancellationToken cancellationToken)
    {
        var product = await catalog.FindProductAsync(productSlug, cancellationToken);
        if (product is null)
        {
            return ReviewErrors.ProductNotFound(productSlug);
        }

        var (items, total) = await reviews.ListForProductAsync(product.ProductId, page.Skip, page.PageSize, cancellationToken);
        return new PagedResult<ReviewDto>(items.Select(ReviewDto.From).ToList(), page.Page, page.PageSize, total);
    }
}
