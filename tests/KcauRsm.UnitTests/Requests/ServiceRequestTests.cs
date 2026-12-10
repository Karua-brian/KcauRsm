using KcauRsm.Domain.Requests.Enums;
using KcauRsm.Domain.Requests;

namespace KcauRsm.UnitTests.Requests;

public sealed class ServiceRequestTests
{
    private static readonly Guid StudentId =
        Guid.NewGuid();

    private static readonly Guid CategoryId =
        Guid.NewGuid();

    private static readonly Guid StaffId =
        Guid.NewGuid();

    private static readonly Guid AdminId =
        Guid.NewGuid();

    private static readonly DateTimeOffset CreatedAt =
        new(2026, 10, 19, 9, 0, 0, TimeSpan.FromHours(3));

    private static ServiceRequest CreateRequest()
    {
        return ServiceRequest.Create(
            reference: "KCA-2026-000001",
            studentId: StudentId,
            categoryId: CategoryId,
            description: "Unable to access university email",
            createdAt: CreatedAt);
    }

    [Fact]
    public void Create_valid_request_should_start_as_submitted()
    {
        // Arrange
        var reference = "KCA-2026-000001";

        // Act
        var request = CreateRequest();

        // Assert
        Assert.NotEqual(Guid.Empty, request.Id);
        Assert.Equal(reference, request.Reference);
        Assert.Equal(StudentId, request.StudentId);
        Assert.Equal(CategoryId, request.CategoryId);
        Assert.Equal(RequestStatus.Submitted, request.Status);
        Assert.Equal(CreatedAt, request.CreatedAt);
        Assert.Equal(CreatedAt, request.UpdatedAt);
        Assert.Null(request.AssignedStaffId);
        Assert.Null(request.ResolutionDetails);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_empty_reference_should_throw(
        string reference)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => ServiceRequest.Create(
                reference,
                StudentId,
                CategoryId,
                "Cannot access email",
                CreatedAt));

        // Assert
        Assert.Equal("reference", exception.ParamName);
    }

    [Fact]
    public void Create_empty_student_id_should_throw()
    {
        Assert.Throws<ArgumentException>(
            () => ServiceRequest.Create(
                "KCA-2026-000001",
                Guid.Empty,
                CategoryId,
                "Cannot access email",
                CreatedAt));
    }

    [Fact]
    public void Create_empty_category_id_should_throw()
    {
        Assert.Throws<ArgumentException>(
            () => ServiceRequest.Create(
                "KCA-2026-000001",
                StudentId,
                Guid.Empty,
                "Cannot access email",
                CreatedAt));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_empty_description_should_throw(
        string description)
    {
        Assert.Throws<ArgumentException>(
            () => ServiceRequest.Create(
                "KCA-2026-000001",
                StudentId,
                CategoryId,
                description,
                CreatedAt));
    }

    [Fact]
    public void Create_should_trim_reference_and_description()
    {
        // Act
        var request = ServiceRequest.Create(
            " KCA-2026-000001 ",
            StudentId,
            CategoryId,
            "  Cannot access email  ",
            CreatedAt);

        // Assert
        Assert.Equal("KCA-2026-000001", request.Reference);
        Assert.Equal("Cannot access email", request.Description);
    }

    [Fact]
    public void Create_should_record_initial_status_history()
    {
        // Act
        var request = CreateRequest();

        // Assert
        var history = Assert.Single(request.StatusHistory);

        Assert.Equal(request.Id, history.ServiceRequestId);
        Assert.Null(history.PreviousStatus);
        Assert.Equal(RequestStatus.Submitted, history.NewStatus);
        Assert.Equal(StudentId, history.ActorId);
        Assert.Equal(CreatedAt, history.OccurredAt);
    }

    [Fact]
    public void AssignTo_submitted_request_should_record_assignment()
    {
        // Arrange
        var request = CreateRequest();
        var assignedAt = CreatedAt.AddMinutes(10);

        // Act
        request.AssignTo(StaffId, AdminId, assignedAt);

        // Assert
        Assert.Equal(StaffId, request.AssignedStaffId);
        Assert.Equal(RequestStatus.Assigned, request.Status);
        Assert.Equal(assignedAt, request.UpdatedAt);

        var history = request.StatusHistory.Last();

        Assert.Equal(RequestStatus.Submitted, history.PreviousStatus);
        Assert.Equal(RequestStatus.Assigned, history.NewStatus);
        Assert.Equal(AdminId, history.ActorId);
        Assert.Equal(assignedAt, history.OccurredAt);
    }

    [Fact]
    public void AssignTo_already_assigned_request_should_throw()
    {
        // Arrange
        var request = CreateRequest();
        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));

        // Act
        var exception = Assert.Throws<InvalidOperationException>(
            () => request.AssignTo(
                Guid.NewGuid(),
                AdminId,
                CreatedAt.AddMinutes(2)));

        // Assert
        Assert.Contains("Only submitted requests can be assigned.", exception.Message);
    }

    [Fact]
    public void StartProgress_assigned_request_should_be_in_progress()
    {
        // Arrange
        var request = CreateRequest();
        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));

        var startedAt = CreatedAt.AddMinutes(2);

        // Act
        request.StartProgress(StaffId, startedAt);

        // Assert
        Assert.Equal(RequestStatus.InProgress, request.Status);
        Assert.Equal(startedAt, request.UpdatedAt);

        var history = request.StatusHistory.Last();

        Assert.Equal(RequestStatus.Assigned, history.PreviousStatus);
        Assert.Equal(RequestStatus.InProgress, history.NewStatus);
        Assert.Equal(StaffId, history.ActorId);
    }

    [Fact]
    public void StartProgress_submitted_request_should_throw()
    {
        // Arrange
        var request = CreateRequest();

        // Act and Assert
        Assert.Throws<InvalidOperationException>(
            () => request.StartProgress(
                StaffId,
                CreatedAt.AddMinutes(1)));
    }

    [Fact]
    public void RequestInformation_should_record_awaiting_information()
    {
        // Arrange
        var request = CreateRequest();

        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));

        var changedAt = CreatedAt.AddMinutes(3);

        // Act
        request.RequestInformation(
            StaffId,
            changedAt,
            "Please provide the error message.");

        // Assert
        Assert.Equal(
            RequestStatus.AwaitingInformation,
            request.Status);

        var history = request.StatusHistory.Last();

        Assert.Equal(RequestStatus.InProgress, history.PreviousStatus);
        Assert.Equal(
            RequestStatus.AwaitingInformation,
            history.NewStatus);

        Assert.Equal(
            "Please provide the error message.",
            history.Note);
    }

    [Fact]
    public void StartProgress_awaiting_information_should_resume_work()
    {
        // Arrange
        var request = CreateRequest();

        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));
        request.RequestInformation(
            StaffId,
            CreatedAt.AddMinutes(3),
            "Please provide the error message.");

        // Act
        request.StartProgress(StaffId, CreatedAt.AddMinutes(4));

        // Assert
        Assert.Equal(RequestStatus.InProgress, request.Status);

        var history = request.StatusHistory.Last();

        Assert.Equal(
            RequestStatus.AwaitingInformation,
            history.PreviousStatus);

        Assert.Equal(RequestStatus.InProgress, history.NewStatus);
    }

    [Fact]
    public void Resolve_without_details_should_throw()
    {
        // Arrange
        var request = CreateRequest();

        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));

        // Act and Assert
        Assert.Throws<ArgumentException>(
            () => request.Resolve(
                StaffId,
                CreatedAt.AddMinutes(3),
                "  "));
    }

    [Fact]
    public void Resolve_in_progress_request_should_store_resolution()
    {
        // Arrange
        var request = CreateRequest();

        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));

        var resolvedAt = CreatedAt.AddMinutes(3);

        // Act
        request.Resolve(
            StaffId,
            resolvedAt,
            "University email access restored.");

        // Assert
        Assert.Equal(RequestStatus.Resolved, request.Status);
        Assert.Equal(
            "University email access restored.",
            request.ResolutionDetails);

        var history = request.StatusHistory.Last();

        Assert.Equal(RequestStatus.InProgress, history.PreviousStatus);
        Assert.Equal(RequestStatus.Resolved, history.NewStatus);
        Assert.Equal(
            "University email access restored.",
            history.Note);
    }

    [Fact]
    public void Resolve_submitted_request_should_throw()
    {
        // Arrange
        var request = CreateRequest();

        // Act and Assert
        Assert.Throws<InvalidOperationException>(
            () => request.Resolve(
                StaffId,
                CreatedAt.AddMinutes(1),
                "Issue fixed."));
    }

    [Fact]
    public void Close_unresolved_request_should_throw()
    {
        // Arrange
        var request = CreateRequest();

        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));

        // Act and Assert
        Assert.Throws<InvalidOperationException>(
            () => request.Close(
                StaffId,
                CreatedAt.AddMinutes(3)));
    }

    [Fact]
    public void Close_resolved_request_should_record_closure()
    {
        // Arrange
        var request = CreateRequest();

        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));
        request.Resolve(
            StaffId,
            CreatedAt.AddMinutes(3),
            "University email access restored.");

        var closedAt = CreatedAt.AddMinutes(4);

        // Act
        request.Close(StaffId, closedAt);

        // Assert
        Assert.Equal(RequestStatus.Closed, request.Status);
        Assert.Equal(closedAt, request.UpdatedAt);

        var history = request.StatusHistory.Last();

        Assert.Equal(RequestStatus.Resolved, history.PreviousStatus);
        Assert.Equal(RequestStatus.Closed, history.NewStatus);
        Assert.Equal(StaffId, history.ActorId);
    }

    [Fact]
    public void StatusHistory_should_preserve_complete_lifecycle()
    {
        // Arrange
        var request = CreateRequest();

        // Act
        request.AssignTo(StaffId, AdminId, CreatedAt.AddMinutes(1));
        request.StartProgress(StaffId, CreatedAt.AddMinutes(2));
        request.Resolve(
            StaffId,
            CreatedAt.AddMinutes(3),
            "University email access restored.");
        request.Close(StaffId, CreatedAt.AddMinutes(4));

        // Assert
        var history = request.StatusHistory.ToArray();

        Assert.Equal(5, history.Length);

        Assert.Collection(
            history,
            item => Assert.Equal(RequestStatus.Submitted, item.NewStatus),
            item => Assert.Equal(RequestStatus.Assigned, item.NewStatus),
            item => Assert.Equal(RequestStatus.InProgress, item.NewStatus),
            item => Assert.Equal(RequestStatus.Resolved, item.NewStatus),
            item => Assert.Equal(RequestStatus.Closed, item.NewStatus));
    }

    [Fact]
    public void Resolve_with_empty_actor_id_should_not_change_request()
    {
        // Arrange: create a request and move it into progress.
        var request = CreateRequest();
        var staffId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        request.AssignTo(staffId, staffId, now);
        request.StartProgress(staffId, now);

        var originalStatus = request.Status;
        var originalUpdatedAt = request.UpdatedAt;
        var originalHistoryCount = request.StatusHistory.Count;

        // Act: attempt an invalid resolution.
        Assert.Throws<ArgumentException>(() =>
            request.Resolve(
                Guid.Empty,
                now.AddMinutes(5),
                "Issue fixed"));

        // Assert: failed operation left the request unchanged.
        Assert.Equal(originalStatus, request.Status);
        Assert.Null(request.ResolutionDetails);
        Assert.Equal(originalUpdatedAt, request.UpdatedAt);
        Assert.Equal(originalHistoryCount, request.StatusHistory.Count);
    }
}
