using KcauRsm.Application.Common.Persistence;

namespace KcauRsm.Application.Requests.StaffProcessing;

public sealed class GetStaffRequestQueueHandler(IServiceRequestRepository requests)
{
    public Task<IReadOnlyList<StaffRequestQueueItem>> HandleAsync(
        GetStaffRequestQueueQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.StaffId == Guid.Empty)
            throw new ArgumentException("Staff ID is required.", nameof(query));

        return requests.GetStaffQueueAsync(
            query.StaffId,
            query.IncludeAll,
            cancellationToken);
    }
}
