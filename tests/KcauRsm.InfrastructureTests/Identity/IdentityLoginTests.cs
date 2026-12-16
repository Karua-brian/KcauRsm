using System.Text.Json;
using KcauRsm.API.Endpoints.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.InfrastructureTests.Identity;

public sealed class IdentityLoginTests
{
    private const string Email = "student@example.test";
    private const string Password = "Student-Only-Test-42!";

    [Fact]
    public async Task Login_with_valid_credentials_issues_a_bearer_token_response()
    {
        await using var provider = IdentityTestServiceProvider.Create(
            new IdentityProvisioningOptions(
                true,
                [new DemoIdentityAccountOptions(Email, Password)],
                [],
                []));
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<IdentityInitializer>().InitializeAsync();

        var context = SetHttpContext(services);
        var result = await LoginEndpoint.HandleAsync(
            new LoginRequest(Email, Password),
            services.GetRequiredService<SignInManager<ApplicationUser>>());

        Assert.IsType<EmptyHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.True(json.RootElement.TryGetProperty("accessToken", out var token));
        Assert.False(string.IsNullOrWhiteSpace(token.GetString()));
        Assert.True(json.RootElement.TryGetProperty("refreshToken", out _));
    }

    [Fact]
    public async Task Login_with_invalid_credentials_returns_unauthorized()
    {
        await using var provider = IdentityTestServiceProvider.Create(
            new IdentityProvisioningOptions(
                true,
                [new DemoIdentityAccountOptions(Email, Password)],
                [],
                []));
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<IdentityInitializer>().InitializeAsync();

        var context = SetHttpContext(services);
        var result = await LoginEndpoint.HandleAsync(
            new LoginRequest(Email, "incorrect password"),
            services.GetRequiredService<SignInManager<ApplicationUser>>());

        var unauthorized = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthorized.StatusCode);
    }

    [Fact]
    public async Task Refresh_with_valid_refresh_token_issues_a_new_access_token()
    {
        await using var provider = IdentityTestServiceProvider.Create(
            new IdentityProvisioningOptions(
                true,
                [new DemoIdentityAccountOptions(Email, Password)],
                [],
                []));
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<IdentityInitializer>().InitializeAsync();

        var context = SetHttpContext(services);
        await LoginEndpoint.HandleAsync(
            new LoginRequest(Email, Password),
            services.GetRequiredService<SignInManager<ApplicationUser>>());

        context.Response.Body.Position = 0;
        using var loginJson = await JsonDocument.ParseAsync(context.Response.Body);
        var refreshToken = loginJson.RootElement
            .GetProperty("refreshToken")
            .GetString();
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));

        context.Response.Body.SetLength(0);
        context.Response.Body.Position = 0;
        var result = await RefreshTokenEndpoint.HandleAsync(
            new RefreshTokenRequest(refreshToken!),
            services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<BearerTokenOptions>>(),
            services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<SignInManager<ApplicationUser>>());

        var signIn = Assert.IsType<SignInHttpResult>(result);
        await signIn.ExecuteAsync(context);

        context.Response.Body.Position = 0;
        using var refreshedJson = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.False(string.IsNullOrWhiteSpace(
            refreshedJson.RootElement.GetProperty("accessToken").GetString()));
    }

    private static DefaultHttpContext SetHttpContext(IServiceProvider services)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            Response = { Body = new MemoryStream() }
        };

        services.GetRequiredService<IHttpContextAccessor>().HttpContext = context;
        return context;
    }
}
