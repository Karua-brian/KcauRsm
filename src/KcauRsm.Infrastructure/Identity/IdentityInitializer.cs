using Microsoft.AspNetCore.Identity;

namespace KcauRsm.Infrastructure.Identity;

public sealed class IdentityInitializer(
    RoleManager<IdentityRole<Guid>> roles,
    UserManager<ApplicationUser> users,
    IdentityProvisioningOptions provisioningOptions)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await CreateRolesAsync(cancellationToken);

        if (!provisioningOptions.IsDevelopment)
            return;

        var accounts = GetConfiguredAccounts();
        EnsureUniqueEmails(accounts);

        foreach (var account in accounts)
            await ProvisionAccountAsync(account, cancellationToken);
    }

    private async Task CreateRolesAsync(CancellationToken cancellationToken)
    {
        foreach (var roleName in IdentityRoles.All)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await roles.RoleExistsAsync(roleName))
                continue;

            var result = await roles.CreateAsync(
                new IdentityRole<Guid>(roleName));

            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create the Identity role '{roleName}'.");
        }
    }

    private IReadOnlyList<ConfiguredAccount> GetConfiguredAccounts()
    {
        var configured = new List<ConfiguredAccount>();
        AddIfConfigured(configured, IdentityRoles.Student, provisioningOptions.Students);
        AddIfConfigured(configured, IdentityRoles.Staff, provisioningOptions.Staff);
        AddIfConfigured(configured, IdentityRoles.Administrator, provisioningOptions.Administrators);
        return configured;
    }

    private static void AddIfConfigured(
        ICollection<ConfiguredAccount> accounts,
        string role,
        IEnumerable<DemoIdentityAccountOptions> options)
    {
        foreach (var option in options)
        {
            if (string.IsNullOrWhiteSpace(option.Email)
                || string.IsNullOrWhiteSpace(option.Password))
            {
                throw new InvalidOperationException(
                    $"Both email and password are required for each development {role} account.");
            }

            accounts.Add(new ConfiguredAccount(role, option.Email, option.Password));
        }
    }

    private static void EnsureUniqueEmails(
        IReadOnlyList<ConfiguredAccount> accounts)
    {
        var duplicate = accounts
            .GroupBy(account => account.Email, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicate is not null)
            throw new InvalidOperationException(
                "Development demo accounts must use different email addresses.");
    }

    private async Task ProvisionAccountAsync(
        ConfiguredAccount account,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await users.FindByEmailAsync(account.Email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = account.Email,
                Email = account.Email,
                EmailConfirmed = true
            };

            var createResult = await users.CreateAsync(user, account.Password);
            if (!createResult.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create the development {account.Role} account. " +
                    "Check the configured email and password against Identity requirements.");

            var roleResult = await users.AddToRoleAsync(user, account.Role);
            if (!roleResult.Succeeded)
                throw new InvalidOperationException(
                    $"Could not assign the development {account.Role} role.");

            return;
        }

        if (!await users.CheckPasswordAsync(user, account.Password))
            throw new InvalidOperationException(
                $"The configured password does not match the existing development {account.Role} account.");

        var userRoles = await users.GetRolesAsync(user);
        if (userRoles.Count != 1
            || !string.Equals(userRoles[0], account.Role, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"The existing development account is not assigned only to the expected {account.Role} role.");
        }
    }

    private sealed record ConfiguredAccount(
        string Role,
        string Email,
        string Password);
}
