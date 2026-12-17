using KcauRsm.Domain.Requests;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Application.Requests.StaffProcessing;
using KcauRsm.Application.Admin.Dashboard;

namespace KcauRsm.Application.Common.Persistence;

public interface IServiceRequestRepository
{
    Task AddAsync(
        ServiceRequest request,
        CancellationToken cancellationToken);

    Task<TrackRequestResult?> GetTrackingByReferenceAsync(
        string reference,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StaffRequestQueueItem>> GetStaffQueueAsync(
        Guid staffId,
        bool includeAll,
        CancellationToken cancellationToken);

    Task<ServiceRequest?> GetForProcessingByReferenceAsync(
        string reference,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        ServiceRequest request,
        CancellationToken cancellationToken);

    Task<AdminDashboardSnapshot> GetAdminDashboardAsync(
        CancellationToken cancellationToken);
}
