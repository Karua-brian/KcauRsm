using KcauRsm.Application.Common.Persistence;

namespace KcauRsm.Application.Requests.TrackRequest;

public sealed class TrackRequestHandler(IServiceRequestRepository requests)
{
    public Task<TrackRequestResult?> HandleAsync(
        TrackRequestQuery query,
        CancellationToken cancellationToken = default)
    {
        return requests.GetTrackingByReferenceAsync(
            query.Reference,
            cancellationToken);
    }
}
