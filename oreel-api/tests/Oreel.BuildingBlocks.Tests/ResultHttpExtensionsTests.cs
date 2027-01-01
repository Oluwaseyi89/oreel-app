using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Oreel.Common.Http;
using Oreel.SharedKernel;

namespace Oreel.BuildingBlocks.Tests;

public class ResultHttpExtensionsTests
{
    [Theory]
    [InlineData(ErrorKind.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorKind.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorKind.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorKind.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorKind.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorKind.Unavailable, StatusCodes.Status503ServiceUnavailable)]
    public void Errors_map_to_problem_details_with_matching_status(ErrorKind kind, int status)
    {
        var error = new Error("cart.full", "The bag is full.", kind);

        var problem = Assert.IsType<ProblemHttpResult>(error.ToProblem());

        Assert.Equal(status, problem.StatusCode);
        Assert.Equal("The bag is full.", problem.ProblemDetails.Detail);
        Assert.Equal("cart.full", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void Successful_result_uses_the_success_mapping()
    {
        Result<int> result = 7;

        var http = result.ToHttpResult(v => TypedResults.Ok(v));

        Assert.Equal(7, Assert.IsType<Ok<int>>(http).Value);
    }

    [Fact]
    public void Failed_result_becomes_a_problem()
    {
        Result<int> result = Error.NotFound("x", "missing");

        var http = result.ToHttpResult(v => TypedResults.Ok(v));

        Assert.Equal(404, Assert.IsType<ProblemHttpResult>(http).StatusCode);
    }
}
