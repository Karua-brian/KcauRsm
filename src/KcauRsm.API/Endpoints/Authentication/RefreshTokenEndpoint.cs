using System.Security.Claims;
using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KcauRsm.API.Endpoints.Authentication;

public static class RefreshTokenEndpoint
{
    public static IEndpointRouteBuilder MapRefreshTokenEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/refresh", HandleAsync)
            .WithName("IdentityRefreshToken")
            .WithTags("Authentication")
            .AllowAnonymous();

        return endpoints;
    }

    public static async Task<IResult> HandleAsync(
        RefreshTokenRequest request,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
        TimeProvider timeProvider,
        SignInManager<ApplicationUser> signInManager)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Results.Unauthorized();

        var protector = bearerTokenOptions
            .Get(IdentityConstants.BearerScheme)
            .RefreshTokenProtector;
        var ticket = protector.Unprotect(request.RefreshToken);

        if (ticket?.Properties?.ExpiresUtc is not { } expiresUtc
            || timeProvider.GetUtcNow() >= expiresUtc)
        {
            return Results.Unauthorized();
        }

        var user = await signInManager.ValidateSecurityStampAsync(
            ticket.Principal);
        if (user is null)
            return Results.Unauthorized();

        ClaimsPrincipal principal =
            await signInManager.CreateUserPrincipalAsync(user);

        return TypedResults.SignIn(
            principal,
            authenticationScheme: IdentityConstants.BearerScheme);
    }
}
