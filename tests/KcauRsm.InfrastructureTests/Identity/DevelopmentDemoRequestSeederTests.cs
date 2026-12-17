using KcauRsm.Domain.Requests.Enums;
using KcauRsm.Infrastructure.Identity;
using KcauRsm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.InfrastructureTests.Identity;

public sealed class DevelopmentDemoRequestSeederTests
{
    [Fact]
    public async Task SeedAsync_creates_25_valid_requests_and_is_idempotent()
    {
        var options = new IdentityProvisioningOptions(
            true,
            Enumerable.Range(1, 5).Select(i => new DemoIdentityAccountOptions(
                $"student{i}@example.test", $"Student-{i}-Test-42!")).ToArray(),
            Enumerable.Range(1, 3).Select(i => new DemoIdentityAccountOptions(
                $"staff{i}@example.test", $"Staff-{i}-Test-42!")).ToArray(),
            []);
        await using var provider = IdentityTestServiceProvider.Create(options);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KcauRsmDbContext>();
        await db.Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<IdentityInitializer>().InitializeAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DevelopmentDemoRequestSeeder>();
        Assert.Equal(25, await seeder.SeedAsync());
        Assert.Equal(0, await seeder.SeedAsync());

        var requests = await db.ServiceRequests
            .Include(request => request.StatusHistory)
            .OrderBy(request => request.Reference)
            .ToListAsync();
        Assert.Equal(25, requests.Count);
        Assert.Equal(
            new[] { 5, 4, 6, 3, 5, 2 },
            Enum.GetValues<RequestStatus>().Select(status =>
                requests.Count(request => request.Status == status)).ToArray());
        Assert.Equal(5, requests.Select(request => request.CategoryId).Distinct().Count());
        Assert.Equal(5, requests.Select(request => request.StudentId).Distinct().Count());
        Assert.Equal(3, requests.Where(request => request.AssignedStaffId is not null)
            .Select(request => request.AssignedStaffId).Distinct().Count());

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var studentIds = (await userManager.GetUsersInRoleAsync(IdentityRoles.Student))
            .Select(user => user.Id).ToHashSet();
        var staffIds = (await userManager.GetUsersInRoleAsync(IdentityRoles.Staff))
            .Select(user => user.Id).ToHashSet();
        var categoryIds = await db.ServiceCategories.Select(category => category.Id).ToHashSetAsync();
        Assert.All(requests, request =>
        {
            Assert.Contains(request.StudentId, studentIds);
            Assert.Contains(request.CategoryId, categoryIds);
            if (request.AssignedStaffId is Guid staffId)
                Assert.Contains(staffId, staffIds);
        });

        foreach (var request in requests)
        {
            var history = request.StatusHistory.OrderBy(item => item.OccurredAt).ToArray();
            Assert.NotEmpty(history);
            Assert.Null(history[0].PreviousStatus);
            Assert.Equal(RequestStatus.Submitted, history[0].NewStatus);
            Assert.Equal(request.StudentId, history[0].ActorId);
            Assert.Equal(request.Status, history[^1].NewStatus);
            for (var index = 1; index < history.Length; index++)
            {
                Assert.Equal(history[index - 1].NewStatus, history[index].PreviousStatus);
                Assert.True(history[index].OccurredAt >= history[index - 1].OccurredAt);
                Assert.Contains(history[index].ActorId, staffIds);
                Assert.Equal(request.Id, history[index].ServiceRequestId);
                Assert.True(IsAllowedTransition(
                    history[index].PreviousStatus!.Value,
                    history[index].NewStatus));
            }
            Assert.Equal(request.UpdatedAt, history[^1].OccurredAt);
        }
    }

    private static bool IsAllowedTransition(RequestStatus previous, RequestStatus next) =>
        (previous, next) is
            (RequestStatus.Submitted, RequestStatus.Assigned) or
            (RequestStatus.Assigned, RequestStatus.InProgress) or
            (RequestStatus.InProgress, RequestStatus.AwaitingInformation) or
            (RequestStatus.InProgress, RequestStatus.Resolved) or
            (RequestStatus.AwaitingInformation, RequestStatus.InProgress) or
            (RequestStatus.Resolved, RequestStatus.Closed);

    [Fact]
    public async Task SeedAsync_preserves_existing_stable_reference_and_does_not_run_outside_development()
    {
        var options = new IdentityProvisioningOptions(
            true,
            Enumerable.Range(1, 5).Select(i => new DemoIdentityAccountOptions(
                $"student{i}@example.test", $"Student-{i}-Test-42!")).ToArray(),
            Enumerable.Range(1, 3).Select(i => new DemoIdentityAccountOptions(
                $"staff{i}@example.test", $"Staff-{i}-Test-42!")).ToArray(),
            []);
        await using var provider = IdentityTestServiceProvider.Create(options);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KcauRsmDbContext>();
        await db.Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<IdentityInitializer>().InitializeAsync();
        var student = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
            .FindByEmailAsync("student1@example.test");
        Assert.NotNull(student);
        var category = await db.ServiceCategories.OrderBy(item => item.Name).FirstAsync();
        var preserved = KcauRsm.Domain.Requests.ServiceRequest.Create(
            "KCAU-DEMO-0001", student.Id, category.Id, "Keep this existing request", DateTimeOffset.UtcNow.AddDays(-20));
        db.ServiceRequests.Add(preserved);
        await db.SaveChangesAsync();

        Assert.Equal(24, await scope.ServiceProvider
            .GetRequiredService<DevelopmentDemoRequestSeeder>().SeedAsync());
        Assert.Equal("Keep this existing request", (await db.ServiceRequests
            .SingleAsync(request => request.Reference == "KCAU-DEMO-0001")).Description);
        Assert.Equal(25, await db.ServiceRequests.CountAsync());

        var nonDevelopment = new DevelopmentDemoRequestSeeder(
            db,
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            options with { IsDevelopment = false });
        Assert.Equal(0, await nonDevelopment.SeedAsync());
        Assert.Equal(25, await db.ServiceRequests.CountAsync());
    }
}
