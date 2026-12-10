using KcauRsm.Application.Requests.TrackRequest;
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

    private static KcauRsmDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<KcauRsmDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new KcauRsmDbContext(options);
    }
}
