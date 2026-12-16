namespace KcauRsm.Infrastructure.Identity;

public sealed record DemoIdentityAccountOptions(
    string? Email,
    string? Password);

public sealed record IdentityProvisioningOptions(
    bool IsDevelopment,
    IReadOnlyList<DemoIdentityAccountOptions> Students,
    IReadOnlyList<DemoIdentityAccountOptions> Staff,
    IReadOnlyList<DemoIdentityAccountOptions> Administrators);
