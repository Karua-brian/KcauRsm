namespace KcauRsm.API.Endpoints.StaffRequests;

public sealed record StaffRequestQueueItemResponse(
    string Reference,
    string Category,
    string Description,
    string Status,
    DateTimeOffset SubmittedAt,
    Guid? AssignedStaffId);
