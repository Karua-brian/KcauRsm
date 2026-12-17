namespace KcauRsm.Application.Admin.Dashboard;

public sealed record GetAdminDashboardResult(
    int TotalRequestCount,
    IReadOnlyList<DashboardStatusCount> RequestsByStatus,
    IReadOnlyList<DashboardCategoryCount> RequestsByCategory,
    IReadOnlyList<DashboardRecentRequest> RecentRequests,
    int ResolvedRequestCount,
    int UnresolvedRequestCount,
    IReadOnlyList<DashboardAssignedStaffCount> RequestsByAssignedStaff);
