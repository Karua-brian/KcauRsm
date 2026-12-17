using KcauRsm.Application.Admin.Dashboard;
using KcauRsm.Infrastructure.Identity;

namespace KcauRsm.API.Endpoints.Admin;

public static class GetAdminDashboardEndpoint
{
    public static IEndpointRouteBuilder MapGetAdminDashboardEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/dashboard", HandleAsync)
            .WithName("GetAdminDashboard")
            .WithTags("Administration")
            .RequireAuthorization(policy => policy.RequireRole(IdentityRoles.Administrator));

        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        GetAdminDashboardHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetAdminDashboardQuery(),
            cancellationToken);

        return Results.Ok(new AdminDashboardResponse(
            result.TotalRequestCount,
            result.RequestsByStatus
                .Select(item => new AdminStatusCountResponse(
                    item.Status.ToString(), item.RequestCount))
                .ToArray(),
            result.RequestsByCategory
                .Select(item => new AdminCategoryCountResponse(
                    item.Category, item.RequestCount))
                .ToArray(),
            result.RecentRequests
                .Select(item => new AdminRecentRequestResponse(
                    item.Reference,
                    item.Category,
                    item.Status.ToString(),
                    item.SubmittedAt,
                    item.AssignedStaffId))
                .ToArray(),
            result.ResolvedRequestCount,
            result.UnresolvedRequestCount,
            result.RequestsByAssignedStaff
                .Select(item => new AdminAssignedStaffCountResponse(
                    item.StaffId, item.RequestCount))
                .ToArray()));
    }
}
