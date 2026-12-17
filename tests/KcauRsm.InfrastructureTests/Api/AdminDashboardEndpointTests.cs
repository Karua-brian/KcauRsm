using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using KcauRsm.API.Endpoints.Admin;
using KcauRsm.Application.Admin.Dashboard;
using KcauRsm.Application.Common.Persistence;
using KcauRsm.Domain.Requests;
using KcauRsm.Domain.Requests.Enums;
using KcauRsm.Infrastructure.Identity;
using KcauRsm.Infrastructure.Persistence;
using KcauRsm.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.InfrastructureTests.Api;

public sealed class AdminDashboardEndpointTests
{
    [Fact]
    public async Task Administrator_receives_aggregates_and_safe_recent_request_projection()
    {
        await using var api = await DashboardTestApi.StartAsync();
        await api.AuthenticateAsAsync(IdentityRoles.Administrator);

        var response = await api.Client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.Equal(3, root.GetProperty("totalRequestCount").GetInt32());
        Assert.Equal(1, root.GetProperty("resolvedRequestCount").GetInt32());
        Assert.Equal(2, root.GetProperty("unresolvedRequestCount").GetInt32());
        Assert.Equal(6, root.GetProperty("requestsByStatus").GetArrayLength());
        Assert.Equal(5, root.GetProperty("requestsByCategory").GetArrayLength());
        Assert.Equal(3, root.GetProperty("recentRequests").GetArrayLength());
        Assert.Equal(1, root.GetProperty("requestsByAssignedStaff").GetArrayLength());
        var statusCounts = root.GetProperty("requestsByStatus").EnumerateArray()
            .ToDictionary(item => item.GetProperty("status").GetString()!,
                item => item.GetProperty("requestCount").GetInt32());
        Assert.Equal(2, statusCounts[RequestStatus.Submitted.ToString()]);
        Assert.Equal(1, statusCounts[RequestStatus.Resolved.ToString()]);
        Assert.Equal(0, statusCounts[RequestStatus.Assigned.ToString()]);
        Assert.Equal(3, statusCounts.Values.Sum());
        var categoryCounts = root.GetProperty("requestsByCategory").EnumerateArray()
            .ToDictionary(item => item.GetProperty("category").GetString()!,
                item => item.GetProperty("requestCount").GetInt32());
        Assert.Equal(3, categoryCounts.Values.Count(count => count == 0));
        Assert.Equal(3, categoryCounts.Values.Sum());
        Assert.Equal(1, root.GetProperty("requestsByAssignedStaff")[0]
            .GetProperty("requestCount").GetInt32());
        var recent = root.GetProperty("recentRequests")[0];
        Assert.True(recent.TryGetProperty("reference", out _));
        Assert.True(recent.TryGetProperty("category", out _));
        Assert.True(recent.TryGetProperty("status", out _));
        Assert.True(recent.TryGetProperty("submittedAt", out _));
        Assert.True(recent.TryGetProperty("assignedStaffId", out _));
        Assert.False(recent.TryGetProperty("studentId", out _));
        Assert.False(recent.TryGetProperty("description", out _));
        Assert.False(root.TryGetProperty("passwordHash", out _));
        Assert.False(root.TryGetProperty("securityStamp", out _));
    }

    [Theory]
    [InlineData(IdentityRoles.Staff)]
    [InlineData(IdentityRoles.Student)]
    public async Task Staff_and_students_are_denied(string role)
    {
        await using var api = await DashboardTestApi.StartAsync();
        await api.AuthenticateAsAsync(role);

        var response = await api.Client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_user_is_rejected()
    {
        await using var api = await DashboardTestApi.StartAsync();
        var response = await api.Client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class DashboardTestApi(WebApplication app) : IAsyncDisposable
    {
        public HttpClient Client { get; } = app.GetTestClient();

        public static async Task<DashboardTestApi> StartAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Services.AddLogging();
            builder.Services.AddDataProtection();
            var databaseName = Guid.NewGuid().ToString();
            builder.Services.AddDbContext<KcauRsmDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
            builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<KcauRsmDbContext>();
            builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
                options.BearerTokenExpiration = TimeSpan.FromMinutes(30));
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = IdentityConstants.BearerScheme;
                options.DefaultChallengeScheme = IdentityConstants.BearerScheme;
                options.DefaultForbidScheme = IdentityConstants.BearerScheme;
            });
            builder.Services.AddAuthorization();
            builder.Services.AddScoped<IServiceRequestRepository, ServiceRequestRepository>();
            builder.Services.AddScoped<GetAdminDashboardHandler>();
            var app = builder.Build();
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<KcauRsmDbContext>();
                await db.Database.EnsureCreatedAsync();
                var categories = await db.ServiceCategories.OrderBy(category => category.Name).ToListAsync();
                var studentId = Guid.NewGuid();
                var staffId = Guid.NewGuid();
                var now = DateTimeOffset.UtcNow.AddDays(-1);
                var requests = new[]
                {
                    ServiceRequest.Create("DASH-001", studentId, categories[0].Id,
                        "Private student description", now),
                    ServiceRequest.Create("DASH-002", Guid.NewGuid(), categories[1].Id,
                        "Second description", now.AddHours(1)),
                    ServiceRequest.Create("DASH-003", Guid.NewGuid(), categories[0].Id,
                        "Third description", now.AddHours(2))
                };
                requests[1].AssignTo(staffId, staffId, now.AddHours(2));
                requests[1].StartProgress(staffId, now.AddHours(3));
                requests[1].Resolve(staffId, now.AddHours(4), "Resolved privately.");
                db.ServiceRequests.AddRange(requests);
                await db.SaveChangesAsync();
            }
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapGet("/_test/token", (string role, Guid userId) =>
            {
                var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Role, role)
                ], IdentityConstants.BearerScheme);
                return Results.SignIn(new ClaimsPrincipal(identity),
                    authenticationScheme: IdentityConstants.BearerScheme);
            }).AllowAnonymous();
            app.MapGetAdminDashboardEndpoint();
            await app.StartAsync();
            return new DashboardTestApi(app);
        }

        public async Task AuthenticateAsAsync(string role)
        {
            var response = await Client.GetAsync($"/_test/token?role={role}&userId={Guid.NewGuid()}");
            response.EnsureSuccessStatusCode();
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer", body.RootElement.GetProperty("accessToken").GetString());
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await app.DisposeAsync();
        }
    }
}
