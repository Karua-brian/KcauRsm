namespace KcauRsm.Application.Requests.StaffProcessing;

public sealed record GetStaffRequestQueueQuery(
    Guid StaffId,
    bool IncludeAll);
