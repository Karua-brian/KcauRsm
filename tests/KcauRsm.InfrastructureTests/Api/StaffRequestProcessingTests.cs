using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using KcauRsm.API.Endpoints.Requests;
using KcauRsm.API.Endpoints.StaffRequests;
using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Common.Services;
using KcauRsm.Application.Requests.StaffProcessing;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Domain.Categories;
using KcauRsm.Domain.Requests;
using KcauRsm.Domain.Requests.Enums;
using KcauRsm.Infrastructure.Identity;
using KcauRsm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.InfrastructureTests.Api;

public sealed class StaffRequestProcessingTests
{
    private static readonly Guid StaffId =
        Guid.Parse("b2000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherStaffId =
        Guid.Parse("b2000000-0000-0000-0000-000000000002");
    private static readonly Guid AdminId =
        Guid.Parse("b3000000-0000-0000-0000-000000000001");
    private static readonly Guid StudentId =
        Guid.Parse("b1000000-0000-0000-0000-000000000001");
    private static readonly Guid CategoryId =
        Guid.Parse("b4000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Staff_queue_returns_unassigned_and_own_requests()
    {
        var unassigned = NewRequest("KCAU-2026-0101");
        var own = NewRequest("KCAU-2026-0102");
        own.AssignTo(StaffId, StaffId, DateTimeOffset.UtcNow);
        var another_staff = NewRequest("KCAU-2026-0103");
        another_staff.AssignTo(OtherStaffId, OtherStaffId, DateTimeOffset.UtcNow);
        await using var api = await StaffTestApi.StartAsync(unassigned, own, another_staff);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.GetAsync("/api/staff/requests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var projectedProperties = body.RootElement[0]
            .EnumerateObject()
            .Select(property => property.Name)
            .Order()
            .ToArray();
        Assert.Equal(
            ["assignedStaffId", "category", "description", "reference", "status", "submittedAt"],
            projectedProperties);
        var items = await response.Content.ReadFromJsonAsync<StaffRequestQueueItemResponse[]>();
        Assert.NotNull(items);
        Assert.Equal(["KCAU-2026-0101", "KCAU-2026-0102"], items.Select(item => item.Reference).Order().ToArray());
        Assert.All(items, item =>
        {
            Assert.Equal("IT Support", item.Category);
            Assert.False(string.IsNullOrWhiteSpace(item.Description));
        });
    }

    [Fact]
    public async Task Administrator_queue_returns_all_requests()
    {
        var unassigned = NewRequest("KCAU-2026-0201");
        var another_staff = NewRequest("KCAU-2026-0202");
        another_staff.AssignTo(OtherStaffId, OtherStaffId, DateTimeOffset.UtcNow);
        await using var api = await StaffTestApi.StartAsync(unassigned, another_staff);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Administrator, AdminId);

        var response = await client.GetAsync("/api/staff/requests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<StaffRequestQueueItemResponse[]>();
        Assert.NotNull(items);
        Assert.Equal(2, items.Length);
    }

    [Fact]
    public async Task Administrator_can_oversee_and_process_request_assigned_to_staff()
    {
        var request = NewRequest("KCAU-2026-0251");
        request.AssignTo(OtherStaffId, OtherStaffId, DateTimeOffset.UtcNow);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Administrator, AdminId);

        var response = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/start",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(RequestStatus.InProgress, request.Status);
        Assert.Equal(AdminId, request.StatusHistory.Last().ActorId);
    }

    [Fact]
    public async Task Student_cannot_access_staff_queue_or_operations()
    {
        var request = NewRequest("KCAU-2026-0301");
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Student, StudentId);

        var queueResponse = await client.GetAsync("/api/staff/requests");
        var actionResponse = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/assign",
            content: null);

        Assert.Equal(HttpStatusCode.Forbidden, queueResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, actionResponse.StatusCode);
        Assert.Null(request.AssignedStaffId);
    }

    [Fact]
    public async Task Staff_can_assign_unassigned_request_to_self()
    {
        var request = NewRequest("KCAU-2026-0401");
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/assign",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(StaffId, request.AssignedStaffId);
        Assert.Equal(RequestStatus.Assigned, request.Status);
        Assert.Equal(StaffId, request.StatusHistory.Last().ActorId);
    }

    [Fact]
    public async Task Staff_cannot_process_request_assigned_to_another_staff_member()
    {
        var request = NewRequest("KCAU-2026-0501");
        request.AssignTo(OtherStaffId, OtherStaffId, DateTimeOffset.UtcNow);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/start",
            content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(RequestStatus.Assigned, request.Status);
    }

    [Fact]
    public async Task Assigned_staff_can_start_progress_and_is_recorded_as_actor()
    {
        var request = NewRequest("KCAU-2026-0601");
        request.AssignTo(StaffId, StaffId, DateTimeOffset.UtcNow);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/start",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(RequestStatus.InProgress, request.Status);
        Assert.Equal(StaffId, request.StatusHistory.Last().ActorId);
    }

    [Fact]
    public async Task Assigned_staff_can_request_information_with_a_meaningful_note()
    {
        var request = NewInProgressRequest("KCAU-2026-0701", StaffId);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsJsonAsync(
            $"/api/staff/requests/{request.Reference}/request-information",
            new RequestInformationRequest("Please attach the fee statement."));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(RequestStatus.AwaitingInformation, request.Status);
        Assert.Equal("Please attach the fee statement.", request.StatusHistory.Last().Note);
        Assert.Equal(StaffId, request.StatusHistory.Last().ActorId);
    }

    [Fact]
    public async Task Request_information_requires_a_nonempty_note()
    {
        var request = NewInProgressRequest("KCAU-2026-0751", StaffId);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsJsonAsync(
            $"/api/staff/requests/{request.Reference}/request-information",
            new RequestInformationRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(RequestStatus.InProgress, request.Status);
    }

    [Fact]
    public async Task Assigned_staff_can_resolve_with_resolution_details()
    {
        var request = NewInProgressRequest("KCAU-2026-0801", StaffId);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsJsonAsync(
            $"/api/staff/requests/{request.Reference}/resolve",
            new ResolveStaffRequest("University email access was restored."));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(RequestStatus.Resolved, request.Status);
        Assert.Equal("University email access was restored.", request.ResolutionDetails);
        Assert.Equal(StaffId, request.StatusHistory.Last().ActorId);
    }

    [Fact]
    public async Task Resolve_requires_resolution_details()
    {
        var request = NewInProgressRequest("KCAU-2026-0851", StaffId);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsJsonAsync(
            $"/api/staff/requests/{request.Reference}/resolve",
            new ResolveStaffRequest("  "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(RequestStatus.InProgress, request.Status);
        Assert.Null(request.ResolutionDetails);
    }

    [Fact]
    public async Task Invalid_transition_returns_conflict()
    {
        var request = NewInProgressRequest("KCAU-2026-0901", StaffId);
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/close",
            content: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(RequestStatus.InProgress, request.Status);
    }

    [Fact]
    public async Task Assigned_staff_can_close_resolved_request()
    {
        var request = NewInProgressRequest("KCAU-2026-1001", StaffId);
        request.Resolve(StaffId, DateTimeOffset.UtcNow, "Issue resolved.");
        await using var api = await StaffTestApi.StartAsync(request);
        var client = await api.AuthenticatedClientAsync(IdentityRoles.Staff, StaffId);

        var response = await client.PostAsync(
            $"/api/staff/requests/{request.Reference}/close",
            content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(RequestStatus.Closed, request.Status);
        Assert.Equal(StaffId, request.StatusHistory.Last().ActorId);
    }

    [Fact]
    public async Task Anonymous_tracking_still_returns_only_public_tracking_fields()
    {
        var request = NewRequest("KCAU-2026-1101");
        await using var api = await StaffTestApi.StartAsync(request);

        var response = await api.Client.GetAsync($"/api/requests/{request.Reference}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var properties = body.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray();
        Assert.Equal(["category", "createdAt", "reference", "status", "updatedAt"], properties);
        Assert.DoesNotContain("studentId", properties);
        Assert.DoesNotContain("description", properties);
    }

    private static ServiceRequest NewRequest(string reference) =>
        ServiceRequest.Create(
            reference,
            StudentId,
            CategoryId,
            "Student description for staff processing.",
            DateTimeOffset.UtcNow);

    private static ServiceRequest NewInProgressRequest(string reference, Guid staffId)
    {
        var request = NewRequest(reference);
        request.AssignTo(staffId, staffId, DateTimeOffset.UtcNow);
        request.StartProgress(staffId, DateTimeOffset.UtcNow);
        return request;
    }

    private sealed class StaffTestApi : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private StaffTestApi(WebApplication app, FakeRequestRepository requests)
        {
            _app = app;
            Requests = requests;
            Client = app.GetTestClient();
        }

        public HttpClient Client { get; }

        private FakeRequestRepository Requests { get; }

        public static async Task<StaffTestApi> StartAsync(params ServiceRequest[] requests)
        {
            var repository = new FakeRequestRepository(requests);
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Services.AddLogging();
            builder.Services.AddDataProtection();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddDbContext<KcauRsmDbContext>(options =>
                options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<KcauRsmDbContext>();
            builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
            {
                options.BearerTokenExpiration = TimeSpan.FromMinutes(30);
                options.RefreshTokenExpiration = TimeSpan.FromDays(7);
            });
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = IdentityConstants.BearerScheme;
                options.DefaultChallengeScheme = IdentityConstants.BearerScheme;
                options.DefaultForbidScheme = IdentityConstants.BearerScheme;
            });
            builder.Services.AddAuthorization();
            builder.Services.AddScoped<GetStaffRequestQueueHandler>();
            builder.Services.AddScoped<ProcessStaffRequestHandler>();
            builder.Services.AddScoped<TrackRequestHandler>();
            builder.Services.AddSingleton<IServiceRequestRepository>(repository);
            builder.Services.AddSingleton<IServiceCategoryRepository>(new FakeCategoryRepository());
            builder.Services.AddSingleton<IRequestReferenceGenerator>(new FakeReferenceGenerator());

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapGet("/_test/token", (string role, Guid userId) =>
            {
                if (role is not IdentityRoles.Student
                    and not IdentityRoles.Staff
                    and not IdentityRoles.Administrator)
                {
                    return Results.NotFound();
                }

                var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Role, role)
                ],
                IdentityConstants.BearerScheme);

                return Results.SignIn(
                    new ClaimsPrincipal(identity),
                    authenticationScheme: IdentityConstants.BearerScheme);
            }).AllowAnonymous();
            app.MapStaffRequestEndpoints();
            app.MapTrackRequestEndpoint();

            await app.StartAsync();
            return new StaffTestApi(app, repository);
        }

        public async Task<HttpClient> AuthenticatedClientAsync(string role, Guid userId)
        {
            var response = await Client.GetAsync(
                $"/_test/token?role={Uri.EscapeDataString(role)}&userId={userId}");
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var token = json.RootElement.GetProperty("accessToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return Client;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _app.DisposeAsync();
        }
    }

    private sealed class FakeRequestRepository(params ServiceRequest[] requests)
        : IServiceRequestRepository
    {
        private readonly List<ServiceRequest> _requests = [.. requests];

        public Task AddAsync(ServiceRequest request, CancellationToken cancellationToken)
        {
            _requests.Add(request);
            return Task.CompletedTask;
        }

        public Task<TrackRequestResult?> GetTrackingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken)
        {
            var request = _requests.SingleOrDefault(item => item.Reference == reference);
            return Task.FromResult(request is null
                ? null
                : new TrackRequestResult(
                    request.Reference,
                    "IT Support",
                    request.Status,
                    request.CreatedAt,
                    request.UpdatedAt));
        }

        public Task<IReadOnlyList<StaffRequestQueueItem>> GetStaffQueueAsync(
            Guid staffId,
            bool includeAll,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<StaffRequestQueueItem> result = _requests
                .Where(request => includeAll
                    || request.AssignedStaffId is null
                    || request.AssignedStaffId == staffId)
                .OrderByDescending(request => request.CreatedAt)
                .Select(request => new StaffRequestQueueItem(
                    request.Reference,
                    "IT Support",
                    request.Description,
                    request.Status,
                    request.CreatedAt,
                    request.AssignedStaffId))
                .ToArray();
            return Task.FromResult(result);
        }

        public Task<ServiceRequest?> GetForProcessingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken) =>
            Task.FromResult(_requests.SingleOrDefault(request => request.Reference == reference));

        public Task SaveChangesAsync(ServiceRequest request, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot> GetAdminDashboardAsync(
            CancellationToken cancellationToken) => Task.FromResult(
                new KcauRsm.Application.Admin.Dashboard.AdminDashboardSnapshot(0, [], [], [], []));
    }

    private sealed class FakeCategoryRepository : IServiceCategoryRepository
    {
        public Task<bool> IsActiveAsync(Guid categoryId, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<ServiceCategory>> GetActiveAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ServiceCategory>>([]);
    }

    private sealed class FakeReferenceGenerator : IRequestReferenceGenerator
    {
        public string Generate() => "KCAU-2026-TEST01";
    }
}
