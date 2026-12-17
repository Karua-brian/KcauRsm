namespace KcauRsm.API.Endpoints.Admin;

public sealed record AdminDashboardResponse(
    int TotalRequestCount,
    IReadOnlyList<AdminStatusCountResponse> RequestsByStatus,
    IReadOnlyList<AdminCategoryCountResponse> RequestsByCategory,
    IReadOnlyList<AdminRecentRequestResponse> RecentRequests,
    int ResolvedRequestCount,
    int UnresolvedRequestCount,
    IReadOnlyList<AdminAssignedStaffCountResponse> RequestsByAssignedStaff);

public sealed record AdminStatusCountResponse(string Status, int RequestCount);

public sealed record AdminCategoryCountResponse(string Category, int RequestCount);

public sealed record AdminRecentRequestResponse(
    string Reference,
    string Category,
    string Status,
    DateTimeOffset SubmittedAt,
    Guid? AssignedStaffId);

public sealed record AdminAssignedStaffCountResponse(Guid StaffId, int RequestCount);
