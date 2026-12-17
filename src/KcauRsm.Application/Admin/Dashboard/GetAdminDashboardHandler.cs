using KcauRsm.Application.Common.Persistence;
using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.Application.Admin.Dashboard;

public sealed class GetAdminDashboardHandler(IServiceRequestRepository requests)
{
    public async Task<GetAdminDashboardResult> HandleAsync(
        GetAdminDashboardQuery query,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await requests.GetAdminDashboardAsync(cancellationToken);
        var statusCounts = Enum.GetValues<RequestStatus>()
            .Select(status => snapshot.RequestsByStatus
                .SingleOrDefault(item => item.Status == status)
                ?? new DashboardStatusCount(status, 0))
            .ToArray();

        var resolvedCount = statusCounts
            .Where(item => item.Status is RequestStatus.Resolved or RequestStatus.Closed)
            .Sum(item => item.RequestCount);

        return new GetAdminDashboardResult(
            snapshot.TotalRequestCount,
            statusCounts,
            snapshot.RequestsByCategory,
            snapshot.RecentRequests,
            resolvedCount,
            snapshot.TotalRequestCount - resolvedCount,
            snapshot.RequestsByAssignedStaff);
    }
}
