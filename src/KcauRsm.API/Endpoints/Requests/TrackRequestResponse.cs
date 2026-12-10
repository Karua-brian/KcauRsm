using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.API.Endpoints.Requests;

public sealed record TrackRequestResponse(
    string Reference,
    string Category,
    RequestStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
