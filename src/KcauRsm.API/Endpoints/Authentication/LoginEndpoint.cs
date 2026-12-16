using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace KcauRsm.API.Endpoints.Authentication;

public static class LoginEndpoint
{
    public static IEndpointRouteBuilder MapLoginEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/login", HandleAsync)
            .WithName("IdentityLogin")
            .WithTags("Authentication")
            .AllowAnonymous();

        return endpoints;
    }

    public static async Task<IResult> HandleAsync(
        LoginRequest request,
        SignInManager<ApplicationUser> signInManager)
    {
        if (string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.Unauthorized();
        }

        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

        var result = await signInManager.PasswordSignInAsync(
            request.Email,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        return result.Succeeded
            ? Results.Empty
            : Results.Unauthorized();
    }
}
