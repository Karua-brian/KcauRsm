using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Application.Requests.StaffProcessing;
using KcauRsm.Domain.Requests;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.Infrastructure.Persistence.Repositories;

public sealed class ServiceRequestRepository(
    KcauRsmDbContext dbContext
) : IServiceRequestRepository
{
    private HashSet<Guid> _loadedStatusHistoryIds = [];

    public async Task AddAsync(
        ServiceRequest request,
        CancellationToken cancellationToken
    )
    {
        await dbContext.ServiceRequests.AddAsync(
            request,
            cancellationToken
        );

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<TrackRequestResult?> GetTrackingByReferenceAsync(
        string reference,
        CancellationToken cancellationToken)
    {
        var result =
            from request in dbContext.ServiceRequests.AsNoTracking()
            join category in dbContext.ServiceCategories.AsNoTracking()
                on request.CategoryId equals category.Id
            where request.Reference == reference
            select new TrackRequestResult(
                request.Reference,
                category.Name,
                request.Status,
                request.CreatedAt,
                request.UpdatedAt);

        return result.SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StaffRequestQueueItem>> GetStaffQueueAsync(
        Guid staffId,
        bool includeAll,
        CancellationToken cancellationToken)
    {
        var query =
            from request in dbContext.ServiceRequests.AsNoTracking()
            join category in dbContext.ServiceCategories.AsNoTracking()
                on request.CategoryId equals category.Id
            where includeAll
                || request.AssignedStaffId == null
                || request.AssignedStaffId == staffId
            orderby request.CreatedAt descending
            select new StaffRequestQueueItem(
                request.Reference,
                category.Name,
                request.Description,
                request.Status,
                request.CreatedAt,
                request.AssignedStaffId);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<ServiceRequest?> GetForProcessingByReferenceAsync(
        string reference,
        CancellationToken cancellationToken)
    {
        var request = await dbContext.ServiceRequests
            .Include(request => request.StatusHistory)
            .SingleOrDefaultAsync(
                request => request.Reference == reference,
                cancellationToken);

        _loadedStatusHistoryIds = request?.StatusHistory
            .Select(history => history.Id)
            .ToHashSet() ?? [];

        return request;
    }

    public async Task SaveChangesAsync(
        ServiceRequest request,
        CancellationToken cancellationToken)
    {
        foreach (var historyEntry in request.StatusHistory)
        {
            if (!_loadedStatusHistoryIds.Contains(historyEntry.Id))
                dbContext.Entry(historyEntry).State = EntityState.Added;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
