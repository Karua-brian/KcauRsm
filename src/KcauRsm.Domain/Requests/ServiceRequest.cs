using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.Domain.Requests;

public sealed class ServiceRequest
{
    private readonly List<RequestStatusHistory> _statusHistory = [];

    public Guid Id { get; private set; }

    public string Reference { get; private set; } = string.Empty;

    public Guid StudentId { get; private set; }

    public Guid CategoryId { get; private set; }

    public Guid? AssignedStaffId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public RequestStatus Status { get; private set; }

    public string? ResolutionDetails { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<RequestStatusHistory> StatusHistory =>
        _statusHistory.AsReadOnly();

    private ServiceRequest()
    {
        // Reserved for Entity Framework Core materialization.
    }

    private ServiceRequest(
        string reference,
        Guid studentId, 
        Guid categoryId,
        string description,
        DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        Reference = reference;
        StudentId = studentId;
        CategoryId = categoryId;
        Description = description;
        Status = RequestStatus.Submitted;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;

        _statusHistory.Add(new RequestStatusHistory(
            Id,
            previousStatus: null,
            newStatus: RequestStatus.Submitted,
            actorId: studentId,
            occurredAt: createdAt,
            note: "Request submitted"));
    }

    public static ServiceRequest Create(
        string reference,
        Guid studentId,
        Guid categoryId,
        string description,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new ArgumentException(
                "Request reference is required.", nameof(reference));

        if (studentId == Guid.Empty)
            throw new ArgumentException(
                "Student ID is required.", nameof(studentId));

        if (categoryId == Guid.Empty)
            throw new ArgumentException(
                "Category ID is required.", nameof(categoryId));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException(
                "Request description is required.", nameof(description));

        return new ServiceRequest(
            reference.Trim(),
            studentId,
            categoryId,
            description.Trim(),
            createdAt);
    }

    public void AssignTo(
        Guid staffId,
        Guid actorId,
        DateTimeOffset occurredAt)
    {
        if (Status != RequestStatus.Submitted)
            throw new InvalidOperationException(
                "Only submitted requests can be assigned.");

        if (staffId == Guid.Empty || actorId == Guid.Empty)
            throw new ArgumentException(
                "Staff and actor IDs are required.");

        AssignedStaffId = staffId;

        ChangeStatus(
            RequestStatus.Assigned,
            actorId,
            occurredAt,
            "Request assigned");
    }

    public void StartProgress(
        Guid actorId,
        DateTimeOffset occurredAt)
    {
        if (Status is not RequestStatus.Assigned
            and not RequestStatus.AwaitingInformation)
        {
            throw new InvalidOperationException(
                "Only assigned or awaiting-information requests " +
                "can return to in-progress.");
        }

        if (actorId == Guid.Empty)
            throw new ArgumentException(
                "Actor ID is required.", nameof(actorId));

        ChangeStatus(
            RequestStatus.InProgress,
            actorId,
            occurredAt,
            "Work started or resumed");
    }

    public void RequestInformation(
        Guid actorId,
        DateTimeOffset occurredAt,
        string note)
    {
        if (Status != RequestStatus.InProgress)
            throw new InvalidOperationException(
                "Only in-progress requests can await information.");

        if (actorId == Guid.Empty)
            throw new ArgumentException(
                "Actor ID is required.", nameof(actorId));

        if (string.IsNullOrWhiteSpace(note))
            throw new ArgumentException(
                "Explain what information is needed.", nameof(note));

        ChangeStatus(
            RequestStatus.AwaitingInformation,
            actorId,
            occurredAt,
            note.Trim());
    }

    public void Resolve(
        Guid actorId,
        DateTimeOffset occurredAt,
        string resolutionDetails)
    {
        if (Status != RequestStatus.InProgress)
            throw new InvalidOperationException(
                "Only in-progress requests can be resolved.");

        if (actorId == Guid.Empty)
            throw new ArgumentException(
                "Actor ID is required.", nameof(actorId));

        if (string.IsNullOrWhiteSpace(resolutionDetails))
            throw new ArgumentException(
                "Resolution details are required.",
                nameof(resolutionDetails));

        ResolutionDetails = resolutionDetails.Trim();

        ChangeStatus(
            RequestStatus.Resolved,
            actorId,
            occurredAt,
            ResolutionDetails);
    }

    public void Close(
        Guid actorId,
        DateTimeOffset occurredAt)
    {
        if (Status != RequestStatus.Resolved)
            throw new InvalidOperationException(
                "Only resolved requests can be closed.");

        if (actorId == Guid.Empty)
            throw new ArgumentException(
                "Actor ID is required.", nameof(actorId));

        ChangeStatus(
            RequestStatus.Closed,
            actorId,
            occurredAt,
            "Request closed");
    }

    private void ChangeStatus(
        RequestStatus newStatus,
        Guid actorId,
        DateTimeOffset occurredAt,
        string? note)
    {
        if (actorId == Guid.Empty)
            throw new ArgumentException(
                "Actor ID is required.", nameof(actorId));

        var previousStatus = Status;

        Status = newStatus;
        UpdatedAt = occurredAt;

        _statusHistory.Add(new RequestStatusHistory(
            Id,
            previousStatus,
            newStatus,
            actorId,
            occurredAt,
            note));
    }
}