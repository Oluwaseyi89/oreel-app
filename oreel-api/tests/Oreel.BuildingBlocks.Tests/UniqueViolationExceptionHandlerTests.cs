using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Oreel.Persistence;

namespace Oreel.BuildingBlocks.Tests;

public class UniqueViolationExceptionHandlerTests
{
    private static DefaultHttpContext Context()
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        return new DefaultHttpContext { RequestServices = services, Response = { Body = new MemoryStream() } };
    }

    [Fact]
    public async Task Unique_violations_become_409_conflicts()
    {
        var context = Context();
        var exception = new DbUpdateException("save failed", new PostgresException("duplicate key", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation));

        var handled = await new UniqueViolationExceptionHandler(context.RequestServices.GetRequiredService<IProblemDetailsService>())
            .TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
    }

    [Fact]
    public async Task Other_exceptions_are_left_alone()
    {
        var context = Context();

        var handled = await new UniqueViolationExceptionHandler(context.RequestServices.GetRequiredService<IProblemDetailsService>())
            .TryHandleAsync(context, new InvalidOperationException(), TestContext.Current.CancellationToken);

        Assert.False(handled);
    }
}
