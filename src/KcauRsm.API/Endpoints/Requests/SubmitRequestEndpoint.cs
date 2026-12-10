using KcauRsm.Application.Requests.SubmitRequest;

namespace KcauRsm.API.Endpoints.Requests;

public static class SubmitRequestEndpoint
{
    public static IEndpointRouteBuilder MapSubmitRequestEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/requests", HandleAsync)
            .WithName("SubmitServiceRequest")
            .WithTags("Requests");

        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        SubmitRequestRequest request,
        SubmitRequestHandler handler,
        CancellationToken cancellationToken)
    {
        if (request.StudentId == Guid.Empty
            || request.CategoryId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.Description)
            || request.Description.Length > 5000)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["request"] =
                ["StudentId, CategoryId, and a description of at most 5000 characters are required."]
            });
        }

        try
        {
            var result = await handler.HandleAsync(
                new SubmitRequestCommand(
                    request.StudentId,
                    request.CategoryId,
                    request.Description),
                cancellationToken);

            return Results.Created(
                $"/api/requests/{result.RequestId}",
                new SubmitRequestResponse(result.RequestId, result.Reference));
        }
        catch (ArgumentException)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["request"] = ["The request data is invalid."]
            });
        }
        catch (InvalidOperationException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Service category unavailable",
                detail: "The selected service category does not exist or is inactive.");
        }
    }
}
