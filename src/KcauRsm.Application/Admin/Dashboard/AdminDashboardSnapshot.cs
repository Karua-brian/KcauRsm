using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.Application.Admin.Dashboard;

public sealed record AdminDashboardSnapshot(
    int TotalRequestCount,
    IReadOnlyList<DashboardStatusCount> RequestsByStatus,
    IReadOnlyList<DashboardCategoryCount> RequestsByCategory,
    IReadOnlyList<DashboardRecentRequest> RecentRequests,
    IReadOnlyList<DashboardAssignedStaffCount> RequestsByAssignedStaff);

public sealed record DashboardStatusCount(RequestStatus Status, int RequestCount);

public sealed record DashboardCategoryCount(string Category, int RequestCount);

public sealed record DashboardRecentRequest(
    string Reference,
    string Category,
    RequestStatus Status,
    DateTimeOffset SubmittedAt,
    Guid? AssignedStaffId);

public sealed record DashboardAssignedStaffCount(Guid StaffId, int RequestCount);
