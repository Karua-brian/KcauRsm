using KcauRsm.Infrastructure;
using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace KcauRsm.InfrastructureTests.Identity;

public sealed class IdentityServiceRegistrationTests
{
    [Fact]
    public async Task AddInfrastructure_registers_guid_identity_and_bearer_services()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddInfrastructure(
            "Host=localhost;Database=kcau-test;Username=test;Password=test",
            IdentityTestServiceProvider.NoDemoAccounts());

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var scopedServices = scope.ServiceProvider;

        Assert.IsType<UserManager<ApplicationUser>>(
            scopedServices.GetRequiredService<UserManager<ApplicationUser>>());
        Assert.IsType<RoleManager<IdentityRole<Guid>>>(
            scopedServices.GetRequiredService<RoleManager<IdentityRole<Guid>>>());

        var schemes = scopedServices
            .GetRequiredService<IAuthenticationSchemeProvider>();
        Assert.NotNull(await schemes.GetSchemeAsync(IdentityConstants.BearerScheme));

        var authentication = scopedServices
            .GetRequiredService<IOptions<AuthenticationOptions>>()
            .Value;
        Assert.Equal(
            IdentityConstants.BearerScheme,
            authentication.DefaultAuthenticateScheme);
        Assert.Equal(
            IdentityConstants.BearerScheme,
            authentication.DefaultChallengeScheme);
    }
}
