using KcauRsm.API.Endpoints.Requests;
using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Domain.Requests;
using KcauRsm.Domain.Requests.Enums;
using Microsoft.AspNetCore.Http;

namespace KcauRsm.InfrastructureTests.Api;

public sealed class TrackRequestEndpointTests
{
    [Fact]
    public async Task HandleAsync_with_existing_reference_returns_ok_tracking_response()
    {
        var result = new TrackRequestResult(
            "KCAU-2026-0001",
            "Finance",
            RequestStatus.Assigned,
            DateTimeOffset.Parse("2026-12-01T08:00:00Z"),
            DateTimeOffset.Parse("2026-12-02T10:30:00Z"));
        var handler = new TrackRequestHandler(new FakeRequestRepository(result));

        var response = await TrackRequestEndpoint.HandleAsync(
            result.Reference,
            handler,
            CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(response);
        var ok = Assert.IsAssignableFrom<IValueHttpResult>(response);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);
        Assert.Equal(
            new TrackRequestResponse(
                result.Reference,
                result.Category,
                result.Status,
                result.CreatedAt,
                result.UpdatedAt),
            ok.Value);
    }

    [Fact]
    public async Task HandleAsync_with_unknown_reference_returns_not_found()
    {
        var handler = new TrackRequestHandler(new FakeRequestRepository(null));

        var response = await TrackRequestEndpoint.HandleAsync(
            "KCAU-UNKNOWN",
            handler,
            CancellationToken.None);

        var notFound = Assert.IsAssignableFrom<IStatusCodeHttpResult>(response);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    private sealed class FakeRequestRepository(TrackRequestResult? result)
        : IServiceRequestRepository
    {
        public Task AddAsync(
            ServiceRequest request,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<TrackRequestResult?> GetTrackingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken) => Task.FromResult(result);

        public Task<IReadOnlyList<KcauRsm.Application.Requests.StaffProcessing.StaffRequestQueueItem>>
            GetStaffQueueAsync(Guid staffId, bool includeAll, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KcauRsm.Application.Requests.StaffProcessing.StaffRequestQueueItem>>([]);

        public Task<ServiceRequest?> GetForProcessingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken) => Task.FromResult<ServiceRequest?>(null);

        public Task SaveChangesAsync(ServiceRequest request, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot> GetAdminDashboardAsync(
            CancellationToken cancellationToken) => Task.FromResult(
                new KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot(0, [], [], [], []));
    }
}
