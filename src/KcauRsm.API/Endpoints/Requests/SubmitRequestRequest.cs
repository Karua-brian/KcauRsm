namespace KcauRsm.API.Endpoints.Requests;

/// <summary>
/// StudentId is a temporary development identity. Production must derive it
/// from authenticated user claims so clients cannot impersonate students.
/// </summary>
public sealed record SubmitRequestRequest(
    Guid StudentId,
    Guid CategoryId,
    string Description);
