using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.InfrastructureTests.Identity;

public sealed class IdentityInitializerTests
{
    [Fact]
    public async Task InitializeAsync_creates_the_three_application_roles()
    {
        await using var provider = IdentityTestServiceProvider.Create(
            IdentityTestServiceProvider.NoDemoAccounts());
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider
            .GetRequiredService<IdentityInitializer>()
            .InitializeAsync();

        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var role in IdentityRoles.All)
            Assert.True(await roles.RoleExistsAsync(role));
    }

    [Fact]
    public async Task InitializeAsync_provisions_development_accounts_with_fixed_roles()
    {
        var provisioningOptions = new IdentityProvisioningOptions(
            IsDevelopment: true,
            Students:
            [
                new DemoIdentityAccountOptions("student@example.test", "Student-Only-Test-42!"),
                new DemoIdentityAccountOptions("student2@example.test", "Student-Two-Test-42!")
            ],
            Staff:
            [
                new DemoIdentityAccountOptions("staff@example.test", "Staff-Only-Test-42!"),
                new DemoIdentityAccountOptions("staff2@example.test", "Staff-Two-Test-42!")
            ],
            Administrators: [new DemoIdentityAccountOptions(
                "administrator@example.test",
                "Admin-Only-Test-42!")]);
        await using var provider = IdentityTestServiceProvider.Create(provisioningOptions);
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider
            .GetRequiredService<IdentityInitializer>()
            .InitializeAsync();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        await AssertUserRoleAsync(users, "student@example.test", IdentityRoles.Student);
        await AssertUserRoleAsync(users, "student2@example.test", IdentityRoles.Student);
        await AssertUserRoleAsync(users, "staff@example.test", IdentityRoles.Staff);
        await AssertUserRoleAsync(users, "staff2@example.test", IdentityRoles.Staff);
        await AssertUserRoleAsync(users, "administrator@example.test", IdentityRoles.Administrator);
    }

    [Fact]
    public async Task InitializeAsync_does_not_provision_demo_accounts_outside_development()
    {
        var provisioningOptions = new IdentityProvisioningOptions(
            IsDevelopment: false,
            Students: [new DemoIdentityAccountOptions(
                "student@example.test",
                "Student-Only-Test-42!")],
            Staff: [],
            Administrators: []);
        await using var provider = IdentityTestServiceProvider.Create(provisioningOptions);
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider
            .GetRequiredService<IdentityInitializer>()
            .InitializeAsync();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await users.FindByEmailAsync("student@example.test"));
    }

    private static async Task AssertUserRoleAsync(
        UserManager<ApplicationUser> users,
        string email,
        string role)
    {
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(user.EmailConfirmed);
        Assert.True(await users.CheckPasswordAsync(user, GetPasswordFor(email)));
        Assert.Equal([role], await users.GetRolesAsync(user));
    }

    private static string GetPasswordFor(string email) => email switch
    {
        "student@example.test" => "Student-Only-Test-42!",
        "student2@example.test" => "Student-Two-Test-42!",
        "staff@example.test" => "Staff-Only-Test-42!",
        "staff2@example.test" => "Staff-Two-Test-42!",
        _ => "Admin-Only-Test-42!"
    };
}
