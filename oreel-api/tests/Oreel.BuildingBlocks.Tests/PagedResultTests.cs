using Oreel.Common.Paging;

namespace Oreel.BuildingBlocks.Tests;

public class PagedResultTests
{
    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    public void Computes_total_pages(int total, int pageSize, int pages)
    {
        var page = new PagedResult<string>([], 1, pageSize, total);

        Assert.Equal(pages, page.TotalPages);
    }

    [Theory]
    [InlineData(0, 0, 1, PageRequest.DefaultPageSize)]
    [InlineData(-3, 500, 1, 100)]
    [InlineData(4, 12, 4, 12)]
    public void Page_request_is_clamped_to_safe_bounds(int page, int size, int expectedPage, int expectedSize)
    {
        var request = PageRequest.Create(page, size);

        Assert.Equal(expectedPage, request.Page);
        Assert.Equal(expectedSize, request.PageSize);
        Assert.Equal((expectedPage - 1) * expectedSize, request.Skip);
    }
}
