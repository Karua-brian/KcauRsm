
namespace KcauRsm.Application.Requests.SubmitRequest;

public sealed record SubmitRequestCommand(
    Guid StudentId,
    Guid CategoryId,
    string Description
);
