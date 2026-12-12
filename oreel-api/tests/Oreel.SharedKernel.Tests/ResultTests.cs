using Oreel.SharedKernel;

namespace Oreel.SharedKernel.Tests;

public class ResultTests
{
    [Fact]
    public void Success_carries_value()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_carries_error_and_hides_value()
    {
        Result<int> result = Error.NotFound("product.not_found", "No such product.");

        Assert.True(result.IsFailure);
        Assert.Equal("product.not_found", result.Error.Code);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Non_generic_result_reports_success_and_failure()
    {
        Assert.True(Result.Success().IsSuccess);

        var failed = Result.Failure(Error.Validation("cart.qty", "Quantity must be positive."));
        Assert.True(failed.IsFailure);
        Assert.Equal(ErrorKind.Validation, failed.Error.Kind);
    }

    [Fact]
    public void Success_has_no_error()
    {
        Assert.Equal(Error.None, Result.Success().Error);
    }
}
