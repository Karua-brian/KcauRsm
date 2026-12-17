using KcauRsm.Domain.Categories;
using KcauRsm.Domain.Requests;
using KcauRsm.Domain.Requests.Enums;
using KcauRsm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.Infrastructure.Identity;

public sealed class DevelopmentDemoRequestSeeder(
    KcauRsmDbContext dbContext,
    UserManager<ApplicationUser> users,
    IdentityProvisioningOptions provisioningOptions)
{
    private const string ReferencePrefix = "KCAU-DEMO-";

    public async Task<int> SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!provisioningOptions.IsDevelopment)
            return 0;

        var existingReferences = await dbContext.ServiceRequests
            .AsNoTracking()
            .Where(request => request.Reference.StartsWith(ReferencePrefix))
            .Select(request => request.Reference)
            .ToHashSetAsync(cancellationToken);

        var missingNumbers = Enumerable.Range(1, 25)
            .Where(number => !existingReferences.Contains(FormatReference(number)))
            .ToArray();

        if (missingNumbers.Length == 0)
            return 0;

        var categories = await dbContext.ServiceCategories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
        if (categories.Count < 5)
            throw new InvalidOperationException(
                "Development request demo data requires all five service categories.");

        var students = (await users.GetUsersInRoleAsync(IdentityRoles.Student))
            .OrderBy(user => user.Email, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToArray();
        var staff = (await users.GetUsersInRoleAsync(IdentityRoles.Staff))
            .OrderBy(user => user.Email, StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToArray();

        if (students.Length < 5 || students.Any(student => student.Id == Guid.Empty))
            throw new InvalidOperationException(
                "Development request demo data requires five provisioned Student accounts.");

        if (staff.Length < 3 || staff.Any(member => member.Id == Guid.Empty))
            throw new InvalidOperationException(
                "Development request demo data requires three provisioned Staff accounts.");

        var now = DateTimeOffset.UtcNow;
        var demoRequests = new List<ServiceRequest>(missingNumbers.Length);

        foreach (var number in missingNumbers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var categoryIndex = (number - 1) % 5;
            var category = categories[categoryIndex];
            var student = students[categoryIndex];
            var request = ServiceRequest.Create(
                FormatReference(number),
                student.Id,
                category.Id,
                GetDescription(category.Name, (number - 1) / 5),
                now.AddDays(-((number % 12) + 1)));

            ApplyTargetWorkflow(request, number, staff, category);
            demoRequests.Add(request);
        }

        dbContext.ServiceRequests.AddRange(demoRequests);
        await dbContext.SaveChangesAsync(cancellationToken);
        return demoRequests.Count;
    }

    private static void ApplyTargetWorkflow(
        ServiceRequest request,
        int number,
        IReadOnlyList<ApplicationUser> staff,
        ServiceCategory category)
    {
        var status = GetTargetStatus(number);
        if (status == RequestStatus.Submitted)
            return;

        var staffIndex = (number - 6) % staff.Count;
        var staffId = staff[staffIndex].Id;
        var submittedAt = request.CreatedAt;
        var assignedAt = submittedAt.AddMinutes(15);
        request.AssignTo(staffId, staffId, assignedAt);

        if (status == RequestStatus.Assigned)
            return;

        var startedAt = assignedAt.AddMinutes(20);
        request.StartProgress(staffId, startedAt);

        if (status == RequestStatus.InProgress)
            return;

        if (status == RequestStatus.AwaitingInformation)
        {
            request.RequestInformation(
                staffId,
                startedAt.AddMinutes(25),
                GetInformationNote(category.Name));
            return;
        }

        var resolvedAt = startedAt.AddHours(2);
        request.Resolve(staffId, resolvedAt, GetResolutionDetails(category.Name));

        if (status == RequestStatus.Closed)
            request.Close(staffId, resolvedAt.AddHours(1));
    }

    private static RequestStatus GetTargetStatus(int number) => number switch
    {
        <= 5 => RequestStatus.Submitted,
        <= 9 => RequestStatus.Assigned,
        <= 15 => RequestStatus.InProgress,
        <= 18 => RequestStatus.AwaitingInformation,
        <= 23 => RequestStatus.Resolved,
        _ => RequestStatus.Closed
    };

    private static string FormatReference(int number) =>
        $"{ReferencePrefix}{number:D4}";

    private static string GetDescription(string category, int scenario) => category switch
    {
        "Finance" => new[]
        {
            "A tuition payment is not appearing in my student portal.",
            "Please clarify the balance shown after my recent payment.",
            "I need help obtaining a fee statement for the current semester.",
            "A duplicate charge appears on my account and needs review.",
            "My payment receipt is missing from the finance portal."
        }[scenario],
        "IT Support" => new[]
        {
            "Campus Wi-Fi disconnects whenever I join an online lecture.",
            "The student portal reports an error when I upload coursework.",
            "I cannot access the computer lab workstation with my account.",
            "The learning platform is not showing my enrolled course.",
            "My multi-factor sign-in prompt is not reaching my device."
        }[scenario],
        "Missing Marks" => new[]
        {
            "The final mark for one completed unit is missing from my portal.",
            "A continuous assessment score is not included in my results.",
            "My supplementary assessment result has not been posted.",
            "The result page shows a blank entry for a completed unit.",
            "Please review the mark recorded for my recent examination."
        }[scenario],
        "University Email" => new[]
        {
            "I cannot sign in to my university email account.",
            "Messages sent to my university mailbox are being returned.",
            "My mailbox has reached its limit and will not accept messages.",
            "I need help setting up university email on my phone.",
            "The password reset link for university email has expired."
        }[scenario],
        _ => new[]
        {
            "Please help update my student contact information.",
            "I need guidance on the process for requesting an official letter.",
            "My student service appointment confirmation has not arrived.",
            "Please advise how to replace a damaged student identification card.",
            "I need assistance with a general student services enquiry."
        }[scenario]
    };

    private static string GetInformationNote(string category) => category switch
    {
        "Finance" => "Please attach the payment receipt and transaction reference.",
        "Missing Marks" => "Please provide the unit code and examination period.",
        "University Email" => "Please confirm your university email address and last sign-in date.",
        "IT Support" => "Please attach a screenshot and include the time the error occurred.",
        _ => "Please provide your student service appointment date and reference."
    };

    private static string GetResolutionDetails(string category) => category switch
    {
        "Finance" => "The account was reviewed and the finance record was updated.",
        "Missing Marks" => "The examination record was verified and the result was posted.",
        "University Email" => "Mailbox access was restored and sign-in was verified.",
        "IT Support" => "The technical issue was corrected and service was verified.",
        _ => "The student services record was updated and the requested guidance was sent."
    };
}
