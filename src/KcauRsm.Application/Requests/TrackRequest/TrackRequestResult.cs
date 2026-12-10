using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.Application.Requests.TrackRequest;

public sealed record TrackRequestResult(
    string Reference,
    string Category,
    RequestStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
