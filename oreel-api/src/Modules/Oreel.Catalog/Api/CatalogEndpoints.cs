using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Catalog.Application;
using Oreel.Common.Http;
using Oreel.Common.Security;

namespace Oreel.Catalog.Api;

public sealed record AddColorRequest(string Name, string Hex);

public sealed record AddVariantRequest(string Sku, string Color, string Size, long PriceCents, long? CompareAtCents, int Stock);

public sealed record AdjustStockRequest(int Delta);

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder api)
    {
        var catalog = api.MapGroup("/catalog").WithTags("Catalog");

        catalog.MapGet("/departments", async (ListDepartments handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.HandleAsync(ct)));

        catalog.MapGet("/products", async ([AsParameters] ProductListQuery query, BrowseProducts handler, CancellationToken ct) =>
            (await handler.HandleAsync(query, ct)).ToHttpResult(page => TypedResults.Ok(page)));

        catalog.MapGet("/products/{slug}", async (string slug, GetProduct handler, CancellationToken ct) =>
            (await handler.HandleAsync(slug, ct)).ToHttpResult(product => TypedResults.Ok(product)));

        var admin = api.MapGroup("/admin/catalog").WithTags("Catalog admin").RequireAuthorization(OreelPolicies.Admin);

        admin.MapPost("/products", async (CreateProductCommand command, CreateProduct handler, CancellationToken ct) =>
            (await handler.HandleAsync(command, ct)).ToHttpResult(slug => TypedResults.Created($"/api/catalog/products/{slug}", new { slug })));

        admin.MapPost("/products/{slug}/colors", async (string slug, AddColorRequest request, AddColor handler, CancellationToken ct) =>
            (await handler.HandleAsync(new AddColorCommand(slug, request.Name, request.Hex), ct)).ToHttpResult(() => TypedResults.NoContent()));

        admin.MapPost("/products/{slug}/variants", async (string slug, AddVariantRequest request, AddVariant handler, CancellationToken ct) =>
            (await handler.HandleAsync(new AddVariantCommand(slug, request.Sku, request.Color, request.Size, request.PriceCents, request.CompareAtCents, request.Stock), ct))
                .ToHttpResult(id => TypedResults.Created($"/api/catalog/products/{slug}", new { id })));

        admin.MapPost("/products/{slug}/publish", async (string slug, PublishProduct handler, CancellationToken ct) =>
            (await handler.HandleAsync(slug, ct)).ToHttpResult(() => TypedResults.NoContent()));

        admin.MapPost("/variants/{id:guid}/stock", async (Guid id, AdjustStockRequest request, AdjustStock handler, CancellationToken ct) =>
            (await handler.HandleAsync(new AdjustStockCommand(id, request.Delta), ct)).ToHttpResult(() => TypedResults.NoContent()));

        return api;
    }
}
