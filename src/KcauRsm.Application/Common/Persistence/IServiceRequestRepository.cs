using KcauRsm.Domain.Requests;
using KcauRsm.Application.Requests.TrackRequest;

namespace KcauRsm.Application.Common.Persistence;

public interface IServiceRequestRepository
{
    Task AddAsync(
        ServiceRequest request,
        CancellationToken cancellationToken);

    Task<TrackRequestResult?> GetTrackingByReferenceAsync(
        string reference,
        CancellationToken cancellationToken);
}
