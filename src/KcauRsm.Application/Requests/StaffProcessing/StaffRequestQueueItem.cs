using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.Application.Requests.StaffProcessing;

public sealed record StaffRequestQueueItem(
    string Reference,
    string Category,
    string Description,
    RequestStatus Status,
    DateTimeOffset SubmittedAt,
    Guid? AssignedStaffId);
