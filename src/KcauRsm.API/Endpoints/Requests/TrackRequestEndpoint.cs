using KcauRsm.Application.Requests.TrackRequest;

namespace KcauRsm.API.Endpoints.Requests;

public static class TrackRequestEndpoint
{
    public static IEndpointRouteBuilder MapTrackRequestEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/requests/{reference}", HandleAsync)
            .WithName("TrackServiceRequest")
            .WithTags("Requests");

        return endpoints;
    }

    public static async Task<IResult> HandleAsync(
        string reference,
        TrackRequestHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new TrackRequestQuery(reference),
            cancellationToken);

        if (result is null)
            return Results.NotFound();

        return Results.Ok(new TrackRequestResponse(
            result.Reference,
            result.Category,
            result.Status,
            result.CreatedAt,
            result.UpdatedAt));
    }
}
