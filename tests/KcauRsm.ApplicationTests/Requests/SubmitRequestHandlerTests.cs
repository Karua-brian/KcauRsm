using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Common.Services;
using KcauRsm.Application.Requests.SubmitRequest;
using KcauRsm.Domain.Requests;
using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.ApplicationTests.Requests;

public sealed class SubmitRequestHandlerTests
{
    [Fact]
    public async Task HandleAsync_with_valid_command_should_save_request()
    {
        // Arrange: prepare fake dependencies.
        var requests = new FakeRequestRepository();
        var categories = new FakeCategoryRepository(isActive: true);
        var references = new FakeReferenceGenerator();

        var handler = new SubmitRequestHandler(
            requests,
            categories,
            references);

        var studentId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var command = new SubmitRequestCommand(
            studentId,
            categoryId,
            "Unable to access university email.");

        // Act: submit the request.
        var result = await handler.HandleAsync(command);

        // Assert: the request was created and saved.
        Assert.NotEqual(Guid.Empty, result.RequestId);
        Assert.NotNull(requests.SavedRequest);
        Assert.Equal("KCAU-2026-TEST01", result.Reference);
        Assert.Equal(result.RequestId, requests.SavedRequest.Id);
        Assert.Equal(studentId, requests.SavedRequest.StudentId);
        Assert.Equal(categoryId, requests.SavedRequest.CategoryId);
        Assert.Equal(
            "Unable to access university email.",
            requests.SavedRequest.Description);

        Assert.Equal(
            RequestStatus.Submitted,
            requests.SavedRequest.Status);

        var initialHistory = Assert.Single(requests.SavedRequest.StatusHistory);
        Assert.Null(initialHistory.PreviousStatus);
        Assert.Equal(RequestStatus.Submitted, initialHistory.NewStatus);
        Assert.Equal(studentId, initialHistory.ActorId);
        Assert.Equal("Request submitted", initialHistory.Note);

        Assert.Equal(1, requests.SaveCallCount);
        Assert.Equal(1, categories.CheckCallCount);
    }

    [Fact]
    public async Task HandleAsync_with_inactive_category_should_not_save()
    {
        // Arrange: the selected category is inactive.
        var requests = new FakeRequestRepository();
        var categories = new FakeCategoryRepository(isActive: false);

        var handler = new SubmitRequestHandler(
            requests,
            categories,
            new FakeReferenceGenerator());

        var command = new SubmitRequestCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "I need help with my student account.");

        // Act and assert: submission is rejected.
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(command));

        // The repository must never receive an invalid request.
        Assert.Equal(0, requests.SaveCallCount);
        Assert.Null(requests.SavedRequest);
    }

    [Fact]
    public async Task HandleAsync_with_empty_student_id_should_not_save()
    {
        // Arrange: the student identity is invalid.
        var requests = new FakeRequestRepository();

        var handler = new SubmitRequestHandler(
            requests,
            new FakeCategoryRepository(isActive: true),
            new FakeReferenceGenerator());

        var command = new SubmitRequestCommand(
            Guid.Empty,
            Guid.NewGuid(),
            "I need help with my student account.");

        // Act and assert.
        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.HandleAsync(command));

        // Validation must happen before persistence.
        Assert.Equal(0, requests.SaveCallCount);
    }

    private sealed class FakeRequestRepository
        : IServiceRequestRepository
    {
        public ServiceRequest? SavedRequest { get; private set; }

        public int SaveCallCount { get; private set; }

        public Task AddAsync(
            ServiceRequest request,
            CancellationToken cancellationToken)
        {
            SaveCallCount++;
            SavedRequest = request;

            return Task.CompletedTask;
        }

        public Task<KcauRsm.Application.Requests.TrackRequest.TrackRequestResult?>
            GetTrackingByReferenceAsync(
                string reference,
                CancellationToken cancellationToken)
        {
            return Task.FromResult<
                KcauRsm.Application.Requests.TrackRequest.TrackRequestResult?>(null);
        }

        public Task<IReadOnlyList<KcauRsm.Application.Requests.StaffProcessing.StaffRequestQueueItem>>
            GetStaffQueueAsync(Guid staffId, bool includeAll, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KcauRsm.Application.Requests.StaffProcessing.StaffRequestQueueItem>>([]);

        public Task<ServiceRequest?> GetForProcessingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken) => Task.FromResult<ServiceRequest?>(null);

        public Task SaveChangesAsync(
            ServiceRequest request,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot> GetAdminDashboardAsync(
            CancellationToken cancellationToken) => Task.FromResult(
                new KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot(0, [], [], [], []));
    }

    private sealed class FakeCategoryRepository(
        bool isActive) : IServiceCategoryRepository
    {
        public int CheckCallCount { get; private set; }

        public Task<bool> IsActiveAsync(
            Guid categoryId,
            CancellationToken cancellationToken)
        {
            CheckCallCount++;

            return Task.FromResult(isActive);
        }

        public Task<IReadOnlyList<KcauRsm.Domain.Categories.ServiceCategory>>
            GetActiveAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<KcauRsm.Domain.Categories.ServiceCategory>>([]);
        }
    }

    private sealed class FakeReferenceGenerator
        : IRequestReferenceGenerator
    {
        public string Generate() => "KCAU-2026-TEST01";
    }
}
