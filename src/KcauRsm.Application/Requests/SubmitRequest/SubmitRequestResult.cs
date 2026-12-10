
namespace KcauRsm.Application.Requests.SubmitRequest;

public sealed record SubmitRequestResult(
    Guid RequestId,
    string Reference
);

