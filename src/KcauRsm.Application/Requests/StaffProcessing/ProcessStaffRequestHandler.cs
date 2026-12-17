using KcauRsm.Application.Common.Persistence;
using KcauRsm.Domain.Requests;

namespace KcauRsm.Application.Requests.StaffProcessing;

public sealed class ProcessStaffRequestHandler(
    IServiceRequestRepository requests)
{
    public async Task<ProcessStaffRequestOutcome> HandleAsync(
        ProcessStaffRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Reference))
            throw new ArgumentException("Request reference is required.", nameof(command));

        if (command.ActorId == Guid.Empty)
            throw new ArgumentException("Staff ID is required.", nameof(command));

        var request = await requests.GetForProcessingByReferenceAsync(
            command.Reference,
            cancellationToken);

        if (request is null)
            return ProcessStaffRequestOutcome.NotFound;

        if (command.Action == StaffRequestAction.AssignToSelf)
        {
            if (request.AssignedStaffId is not null)
                return ProcessStaffRequestOutcome.Conflict;

            request.AssignTo(command.ActorId, command.ActorId, DateTimeOffset.UtcNow);
        }
        else
        {
            if (!command.CanOverseeAll
                && request.AssignedStaffId != command.ActorId)
            {
                return ProcessStaffRequestOutcome.Forbidden;
            }

            ApplyAction(request, command);
        }

        await requests.SaveChangesAsync(request, cancellationToken);
        return ProcessStaffRequestOutcome.Updated;
    }

    private static void ApplyAction(
        ServiceRequest request,
        ProcessStaffRequestCommand command)
    {
        var now = DateTimeOffset.UtcNow;

        switch (command.Action)
        {
            case StaffRequestAction.StartProgress:
                request.StartProgress(command.ActorId, now);
                break;
            case StaffRequestAction.RequestInformation:
                request.RequestInformation(command.ActorId, now, command.Note ?? string.Empty);
                break;
            case StaffRequestAction.Resolve:
                request.Resolve(command.ActorId, now, command.Note ?? string.Empty);
                break;
            case StaffRequestAction.Close:
                request.Close(command.ActorId, now);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), "Unknown staff request action.");
        }
    }
}
