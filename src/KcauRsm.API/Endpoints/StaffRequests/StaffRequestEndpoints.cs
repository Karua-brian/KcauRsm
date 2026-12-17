using System.Security.Claims;
using KcauRsm.Application.Requests.StaffProcessing;
using KcauRsm.Infrastructure.Identity;

namespace KcauRsm.API.Endpoints.StaffRequests;

public static class StaffRequestEndpoints
{
    public static IEndpointRouteBuilder MapStaffRequestEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff/requests")
            .WithTags("Staff Requests")
            .RequireAuthorization(policy => policy.RequireRole(
                IdentityRoles.Staff,
                IdentityRoles.Administrator));

        group.MapGet("", GetQueueAsync).WithName("GetStaffRequestQueue");
        group.MapPost("/{reference}/assign", AssignAsync).WithName("AssignRequestToSelf");
        group.MapPost("/{reference}/start", StartProgressAsync).WithName("StartRequestProgress");
        group.MapPost("/{reference}/request-information", RequestInformationAsync)
            .WithName("RequestMoreInformation");
        group.MapPost("/{reference}/resolve", ResolveAsync).WithName("ResolveRequest");
        group.MapPost("/{reference}/close", CloseAsync).WithName("CloseRequest");

        return endpoints;
    }

    private static async Task<IResult> GetQueueAsync(
        ClaimsPrincipal principal,
        GetStaffRequestQueueHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetActor(principal, out var actorId, out var canOverseeAll))
            return Results.Unauthorized();

        var items = await handler.HandleAsync(
            new GetStaffRequestQueueQuery(actorId, canOverseeAll),
            cancellationToken);

        return Results.Ok(items.Select(item => new StaffRequestQueueItemResponse(
            item.Reference,
            item.Category,
            item.Description,
            item.Status.ToString(),
            item.SubmittedAt,
            item.AssignedStaffId)));
    }

    private static Task<IResult> AssignAsync(
        string reference,
        ClaimsPrincipal principal,
        ProcessStaffRequestHandler handler,
        CancellationToken cancellationToken) =>
        ProcessAsync(reference, principal, handler, StaffRequestAction.AssignToSelf, null, cancellationToken);

    private static Task<IResult> StartProgressAsync(
        string reference,
        ClaimsPrincipal principal,
        ProcessStaffRequestHandler handler,
        CancellationToken cancellationToken) =>
        ProcessAsync(reference, principal, handler, StaffRequestAction.StartProgress, null, cancellationToken);

    private static Task<IResult> RequestInformationAsync(
        string reference,
        RequestInformationRequest request,
        ClaimsPrincipal principal,
        ProcessStaffRequestHandler handler,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Note))
            return Task.FromResult<IResult>(ValidationError("A meaningful note is required."));

        return ProcessAsync(
            reference,
            principal,
            handler,
            StaffRequestAction.RequestInformation,
            request.Note,
            cancellationToken);
    }

    private static Task<IResult> ResolveAsync(
        string reference,
        ResolveStaffRequest request,
        ClaimsPrincipal principal,
        ProcessStaffRequestHandler handler,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ResolutionDetails))
            return Task.FromResult<IResult>(ValidationError("Resolution details are required."));

        return ProcessAsync(
            reference,
            principal,
            handler,
            StaffRequestAction.Resolve,
            request.ResolutionDetails,
            cancellationToken);
    }

    private static Task<IResult> CloseAsync(
        string reference,
        ClaimsPrincipal principal,
        ProcessStaffRequestHandler handler,
        CancellationToken cancellationToken) =>
        ProcessAsync(reference, principal, handler, StaffRequestAction.Close, null, cancellationToken);

    private static async Task<IResult> ProcessAsync(
        string reference,
        ClaimsPrincipal principal,
        ProcessStaffRequestHandler handler,
        StaffRequestAction action,
        string? note,
        CancellationToken cancellationToken)
    {
        if (!TryGetActor(principal, out var actorId, out var canOverseeAll))
            return Results.Unauthorized();

        try
        {
            var result = await handler.HandleAsync(
                new ProcessStaffRequestCommand(reference, actorId, canOverseeAll, action, note),
                cancellationToken);

            return result switch
            {
                ProcessStaffRequestOutcome.Updated => Results.NoContent(),
                ProcessStaffRequestOutcome.NotFound => Results.NotFound(),
                ProcessStaffRequestOutcome.Forbidden => Results.Forbid(),
                ProcessStaffRequestOutcome.Conflict => Results.Conflict(),
                _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
            };
        }
        catch (ArgumentException)
        {
            return ValidationError("The request data is invalid.");
        }
        catch (InvalidOperationException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Invalid request transition",
                detail: "The request cannot move to that state from its current status.");
        }
    }

    private static bool TryGetActor(
        ClaimsPrincipal principal,
        out Guid actorId,
        out bool canOverseeAll)
    {
        canOverseeAll = principal.IsInRole(IdentityRoles.Administrator);
        return Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out actorId)
            && actorId != Guid.Empty;
    }

    private static IResult ValidationError(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["request"] = [message]
        });
}
