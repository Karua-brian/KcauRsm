namespace KcauRsm.Application.Requests.StaffProcessing;

public enum StaffRequestAction
{
    AssignToSelf,
    StartProgress,
    RequestInformation,
    Resolve,
    Close
}

public sealed record ProcessStaffRequestCommand(
    string Reference,
    Guid ActorId,
    bool CanOverseeAll,
    StaffRequestAction Action,
    string? Note = null);

public enum ProcessStaffRequestOutcome
{
    Updated,
    NotFound,
    Forbidden,
    Conflict
}
