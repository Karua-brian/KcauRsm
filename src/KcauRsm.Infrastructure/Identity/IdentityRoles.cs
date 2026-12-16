namespace KcauRsm.Infrastructure.Identity;

public static class IdentityRoles
{
    public const string Student = "Student";
    public const string Staff = "Staff";
    public const string Administrator = "Administrator";

    public static IReadOnlyList<string> All { get; } =
        [Student, Staff, Administrator];
}
