namespace KcauRsm.API.Endpoints.Requests;

public sealed record SubmitRequestRequest(
    Guid CategoryId,
    string Description);
