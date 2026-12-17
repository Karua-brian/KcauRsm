using KcauRsm.Infrastructure.Identity;
using KcauRsm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.InfrastructureTests.Identity;

internal static class IdentityTestServiceProvider
{
    public static ServiceProvider Create(
        IdentityProvisioningOptions provisioningOptions)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<KcauRsmDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityApiEndpoints<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<KcauRsmDbContext>();
        services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
        {
            options.BearerTokenExpiration = TimeSpan.FromMinutes(30);
            options.RefreshTokenExpiration = TimeSpan.FromDays(7);
        });
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = IdentityConstants.BearerScheme;
            options.DefaultChallengeScheme = IdentityConstants.BearerScheme;
            options.DefaultForbidScheme = IdentityConstants.BearerScheme;
        });
        services.AddSingleton(provisioningOptions);
        services.AddScoped<IdentityInitializer>();
        services.AddScoped<DevelopmentDemoRequestSeeder>();

        return services.BuildServiceProvider();
    }

    public static IdentityProvisioningOptions NoDemoAccounts(bool isDevelopment = false) =>
        new(isDevelopment, [], [], []);
}
