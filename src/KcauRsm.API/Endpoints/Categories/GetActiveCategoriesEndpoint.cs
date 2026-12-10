using KcauRsm.Application.Categories.GetActiveCategories;

namespace KcauRsm.API.Endpoints.Categories;

public static class GetActiveCategoriesEndpoint
{
    public static IEndpointRouteBuilder MapGetActiveCategoriesEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/categories", HandleAsync)
            .WithName("GetActiveCategories")
            .WithTags("Categories");

        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        GetActiveCategoriesHandler handler,
        CancellationToken cancellationToken)
    {
        var categories = await handler.HandleAsync(
            new GetActiveCategoriesQuery(),
            cancellationToken);

        var response = categories
            .Select(category => new ActiveCategoryResponse(
                category.Id,
                category.Name))
            .ToArray();

        return Results.Ok(response);
    }

}
