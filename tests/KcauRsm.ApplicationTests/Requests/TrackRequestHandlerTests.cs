using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.ApplicationTests.Requests;

public sealed class TrackRequestHandlerTests
{
    [Fact]
    public async Task HandleAsync_with_existing_reference_returns_tracking_result()
    {
        var expected = new TrackRequestResult(
            "KCAU-2026-0001",
            "IT Support",
            RequestStatus.InProgress,
            DateTimeOffset.Parse("2026-12-01T08:00:00Z"),
            DateTimeOffset.Parse("2026-12-02T10:30:00Z"));
        var repository = new FakeRequestRepository(expected);
        var handler = new TrackRequestHandler(repository);

        var result = await handler.HandleAsync(
            new TrackRequestQuery(expected.Reference));

        Assert.Equal(expected, result);
        Assert.Equal(expected.Reference, repository.LookedUpReference);
    }

    [Fact]
    public async Task HandleAsync_with_unknown_reference_returns_null()
    {
        var handler = new TrackRequestHandler(new FakeRequestRepository(null));

        var result = await handler.HandleAsync(
            new TrackRequestQuery("KCAU-UNKNOWN"));

        Assert.Null(result);
    }

    private sealed class FakeRequestRepository(TrackRequestResult? result)
        : IServiceRequestRepository
    {
        public string? LookedUpReference { get; private set; }

        public Task AddAsync(
            KcauRsm.Domain.Requests.ServiceRequest request,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<TrackRequestResult?> GetTrackingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken)
        {
            LookedUpReference = reference;
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<KcauRsm.Application.Requests.StaffProcessing.StaffRequestQueueItem>>
            GetStaffQueueAsync(Guid staffId, bool includeAll, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KcauRsm.Application.Requests.StaffProcessing.StaffRequestQueueItem>>([]);

        public Task<KcauRsm.Domain.Requests.ServiceRequest?> GetForProcessingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken) =>
            Task.FromResult<KcauRsm.Domain.Requests.ServiceRequest?>(null);

        public Task SaveChangesAsync(
            KcauRsm.Domain.Requests.ServiceRequest request,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot> GetAdminDashboardAsync(
            CancellationToken cancellationToken) => Task.FromResult(
                new KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot(0, [], [], [], []));
    }
}
