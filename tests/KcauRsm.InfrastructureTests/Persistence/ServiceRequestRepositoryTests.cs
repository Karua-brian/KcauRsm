using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Application.Requests.StaffProcessing;
using KcauRsm.Domain.Categories;
using KcauRsm.Domain.Requests;
using KcauRsm.Domain.Requests.Enums;
using KcauRsm.Infrastructure.Persistence;
using KcauRsm.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.InfrastructureTests.Persistence;

public sealed class ServiceRequestRepositoryTests
{
    [Fact]
    public async Task GetTrackingByReferenceAsync_returns_permitted_progress_fields()
    {
        await using var dbContext = CreateDbContext();
        var category = ServiceCategory.Create("Finance");
        var createdAt = DateTimeOffset.Parse("2026-12-01T08:00:00Z");
        var updatedAt = DateTimeOffset.Parse("2026-12-02T10:30:00Z");
        var request = ServiceRequest.Create(
            "KCAU-2026-0001",
            Guid.NewGuid(),
            category.Id,
            "Private description must not be returned.",
            createdAt);
        request.AssignTo(Guid.NewGuid(), Guid.NewGuid(), updatedAt);

        dbContext.ServiceCategories.Add(category);
        dbContext.ServiceRequests.Add(request);
        await dbContext.SaveChangesAsync();

        var repository = new ServiceRequestRepository(dbContext);

        var result = await repository.GetTrackingByReferenceAsync(
            request.Reference,
            CancellationToken.None);

        Assert.Equal(
            new TrackRequestResult(
                "KCAU-2026-0001",
                "Finance",
                RequestStatus.Assigned,
                createdAt,
                updatedAt),
            result);
    }

    [Fact]
    public async Task GetTrackingByReferenceAsync_returns_null_when_reference_is_unknown()
    {
        await using var dbContext = CreateDbContext();
        var repository = new ServiceRequestRepository(dbContext);

        var result = await repository.GetTrackingByReferenceAsync(
            "KCAU-UNKNOWN",
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetStaffQueueAsync_filters_for_staff_and_includes_all_for_admin()
    {
        await using var dbContext = CreateDbContext();
        var category = ServiceCategory.Create("IT Support");
        var staffId = Guid.NewGuid();
        var otherStaffId = Guid.NewGuid();
        var unassigned = CreateRequest("KCAU-2026-0101", category.Id);
        var assignedToStaff = CreateRequest("KCAU-2026-0102", category.Id);
        assignedToStaff.AssignTo(staffId, staffId, DateTimeOffset.UtcNow);
        var assignedToOther = CreateRequest("KCAU-2026-0103", category.Id);
        assignedToOther.AssignTo(otherStaffId, otherStaffId, DateTimeOffset.UtcNow);

        dbContext.ServiceCategories.Add(category);
        dbContext.ServiceRequests.AddRange(unassigned, assignedToStaff, assignedToOther);
        await dbContext.SaveChangesAsync();
        var repository = new ServiceRequestRepository(dbContext);

        var staffQueue = await repository.GetStaffQueueAsync(
            staffId,
            includeAll: false,
            CancellationToken.None);
        var adminQueue = await repository.GetStaffQueueAsync(
            Guid.NewGuid(),
            includeAll: true,
            CancellationToken.None);

        Assert.Equal(2, staffQueue.Count);
        Assert.DoesNotContain(staffQueue, item => item.Reference == assignedToOther.Reference);
        Assert.Contains(staffQueue, item => item.Reference == unassigned.Reference && item.Category == "IT Support");
        Assert.Equal(3, adminQueue.Count);
        Assert.Contains(adminQueue, item => item.AssignedStaffId == otherStaffId);
    }

    [Fact]
    public async Task SaveChangesAsync_persists_transition_and_status_history_together()
    {
        await using var dbContext = CreateDbContext();
        var category = ServiceCategory.Create("IT Support");
        var request = CreateRequest("KCAU-2026-0201", category.Id);
        dbContext.ServiceCategories.Add(category);
        dbContext.ServiceRequests.Add(request);
        await dbContext.SaveChangesAsync();
        var repository = new ServiceRequestRepository(dbContext);
        var staffId = Guid.NewGuid();

        var trackedRequest = await repository.GetForProcessingByReferenceAsync(
            request.Reference,
            CancellationToken.None);
        Assert.NotNull(trackedRequest);
        trackedRequest.AssignTo(staffId, staffId, DateTimeOffset.UtcNow);
        await repository.SaveChangesAsync(trackedRequest, CancellationToken.None);
        dbContext.ChangeTracker.Clear();

        var persistedRequest = await dbContext.ServiceRequests
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Reference == request.Reference);

        Assert.Equal(RequestStatus.Assigned, persistedRequest.Status);
        Assert.Equal(staffId, persistedRequest.AssignedStaffId);
        Assert.Equal(staffId, persistedRequest.StatusHistory.Last().ActorId);
        Assert.Equal(2, persistedRequest.StatusHistory.Count);
    }

    private static ServiceRequest CreateRequest(string reference, Guid categoryId) =>
        ServiceRequest.Create(
            reference,
            Guid.NewGuid(),
            categoryId,
            "Assistance is requested.",
            DateTimeOffset.UtcNow);

    private static KcauRsmDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<KcauRsmDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new KcauRsmDbContext(options);
    }
}
