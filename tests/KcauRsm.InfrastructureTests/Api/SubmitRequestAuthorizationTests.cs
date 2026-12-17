using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using KcauRsm.API.Endpoints.Requests;
using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Common.Services;
using KcauRsm.Application.Requests.SubmitRequest;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Domain.Categories;
using KcauRsm.Domain.Requests;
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

public sealed class SubmitRequestAuthorizationTests
{
    private static readonly Guid CategoryId =
        Guid.Parse("a1000000-0000-0000-0000-000000000001");
    private static readonly Guid StudentId =
        Guid.Parse("a2000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Student_can_submit_and_initial_history_uses_authenticated_student_id()
    {
        await using var api = await SubmissionTestApi.StartAsync();
        var client = await api.AuthenticatedClientAsync("student@example.test");

        var response = await client.PostAsJsonAsync("/api/requests", new
        {
            CategoryId,
            Description = "Unable to access university email."
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SubmitRequestResponse>();
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.RequestId);
        Assert.Equal("KCAU-2026-TEST01", result.Reference);

        var savedRequest = Assert.IsType<ServiceRequest>(api.Requests.SavedRequest);
        Assert.Equal(api.StudentId, savedRequest.StudentId);
        var initialHistory = Assert.Single(savedRequest.StatusHistory);
        Assert.Equal(api.StudentId, initialHistory.ActorId);
    }

    [Theory]
    [InlineData("staff@example.test")]
    [InlineData("administrator@example.test")]
    public async Task Staff_and_administrator_are_forbidden_from_submitting(string email)
    {
        await using var api = await SubmissionTestApi.StartAsync();
        var client = await api.AuthenticatedClientAsync(email);

        var response = await client.PostAsJsonAsync("/api/requests", ValidRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(api.Requests.SavedRequest);
    }

    [Fact]
    public async Task Unauthenticated_client_is_rejected()
    {
        await using var api = await SubmissionTestApi.StartAsync();

        var response = await api.Client.PostAsJsonAsync("/api/requests", ValidRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(api.Requests.SavedRequest);
    }

    [Fact]
    public async Task Client_supplied_student_id_does_not_override_authenticated_identity()
    {
        await using var api = await SubmissionTestApi.StartAsync();
        var client = await api.AuthenticatedClientAsync("student@example.test");
        var attackerChosenId = Guid.NewGuid();

        var response = await client.PostAsJsonAsync("/api/requests", new
        {
            StudentId = attackerChosenId,
            CategoryId,
            Description = "Please do not let the request impersonate another student."
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var savedRequest = Assert.IsType<ServiceRequest>(api.Requests.SavedRequest);
        Assert.Equal(api.StudentId, savedRequest.StudentId);
        Assert.NotEqual(attackerChosenId, savedRequest.StudentId);
        Assert.Equal(api.StudentId, Assert.Single(savedRequest.StatusHistory).ActorId);
    }

    [Fact]
    public async Task Inactive_category_is_rejected_without_saving()
    {
        await using var api = await SubmissionTestApi.StartAsync(categoryIsActive: false);
        var client = await api.AuthenticatedClientAsync("student@example.test");

        var response = await client.PostAsJsonAsync("/api/requests", ValidRequest());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(api.Requests.SavedRequest);
    }

    private static object ValidRequest() => new
    {
        CategoryId,
        Description = "Unable to access university email."
    };

    private sealed class SubmissionTestApi : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private SubmissionTestApi(WebApplication app, FakeRequestRepository requests, Guid studentId)
        {
            _app = app;
            Requests = requests;
            StudentId = studentId;
            Client = app.GetTestClient();
        }

        public HttpClient Client { get; }

        public FakeRequestRepository Requests { get; }

        public Guid StudentId { get; }

        public static async Task<SubmissionTestApi> StartAsync(
            bool categoryIsActive = true)
        {
            var requests = new FakeRequestRepository();
            var categories = new FakeCategoryRepository(categoryIsActive);
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Services.AddLogging();
            builder.Services.AddDataProtection();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddDbContext<KcauRsmDbContext>(options =>
                options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.SignIn.RequireConfirmedAccount = true;
                })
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
            builder.Services.AddScoped<SubmitRequestHandler>();
            builder.Services.AddSingleton<IServiceRequestRepository>(requests);
            builder.Services.AddSingleton<IServiceCategoryRepository>(categories);
            builder.Services.AddSingleton<IRequestReferenceGenerator>(new FakeReferenceGenerator());

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            // Mint protected test tokens through the same bearer scheme used by the API.
            app.MapGet("/_test/token/{role}", (string role) =>
            {
                var (userId, email) = role switch
                {
                    IdentityRoles.Student =>
                        (SubmitRequestAuthorizationTests.StudentId, "student@example.test"),
                    IdentityRoles.Staff => (Guid.NewGuid(), "staff@example.test"),
                    IdentityRoles.Administrator => (Guid.NewGuid(), "administrator@example.test"),
                    _ => (Guid.Empty, string.Empty)
                };

                if (userId == Guid.Empty)
                    return Results.NotFound();

                var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Name, email),
                    new Claim(ClaimTypes.Role, role)
                ],
                IdentityConstants.BearerScheme);

                return Results.SignIn(
                    new ClaimsPrincipal(identity),
                    authenticationScheme: IdentityConstants.BearerScheme);
            }).AllowAnonymous();
            app.MapSubmitRequestEndpoint();

            await app.StartAsync();
            return new SubmissionTestApi(app, requests, SubmitRequestAuthorizationTests.StudentId);
        }

        public async Task<HttpClient> AuthenticatedClientAsync(string email)
        {
            var role = email switch
            {
                "student@example.test" => IdentityRoles.Student,
                "staff@example.test" => IdentityRoles.Staff,
                "administrator@example.test" => IdentityRoles.Administrator,
                _ => throw new ArgumentOutOfRangeException(nameof(email))
            };
            var response = await Client.GetAsync($"/_test/token/{role}");
            response.EnsureSuccessStatusCode();

            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync());
            var token = json.RootElement.GetProperty("accessToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));

            Client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            return Client;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _app.DisposeAsync();
        }
    }

    private sealed class FakeRequestRepository : IServiceRequestRepository
    {
        public ServiceRequest? SavedRequest { get; private set; }

        public Task AddAsync(ServiceRequest request, CancellationToken cancellationToken)
        {
            SavedRequest = request;
            return Task.CompletedTask;
        }

        public Task<TrackRequestResult?> GetTrackingByReferenceAsync(
            string reference,
            CancellationToken cancellationToken) => Task.FromResult<TrackRequestResult?>(null);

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

    private sealed class FakeCategoryRepository(bool isActive) : IServiceCategoryRepository
    {
        public Task<bool> IsActiveAsync(Guid categoryId, CancellationToken cancellationToken) =>
            Task.FromResult(isActive);

        public Task<IReadOnlyList<ServiceCategory>> GetActiveAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ServiceCategory>>([]);
    }

    private sealed class FakeReferenceGenerator : IRequestReferenceGenerator
    {
        public string Generate() => "KCAU-2026-TEST01";
    }
}
