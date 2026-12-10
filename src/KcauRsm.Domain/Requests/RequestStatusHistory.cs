using KcauRsm.Domain.Requests.Enums;

namespace KcauRsm.Domain.Requests;

public sealed class RequestStatusHistory
{
    public Guid Id { get; private set; }

    public Guid ServiceRequestId { get; private set; }

    public RequestStatus? PreviousStatus { get; private set; }

    public RequestStatus NewStatus { get; private set; }

    public Guid ActorId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string? Note { get; private set; }

    private RequestStatusHistory()
    {
        // Reserved for Entity Framework Core materialization.
    }

    internal RequestStatusHistory(
        Guid serviceRequestId,
        RequestStatus? previousStatus,
        RequestStatus newStatus,
        Guid actorId,
        DateTimeOffset occurredAt,
        string? note)
    {
        Id = Guid.NewGuid();
        ServiceRequestId = serviceRequestId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        ActorId = actorId;
        OccurredAt = occurredAt;
        Note = note;
    }
}