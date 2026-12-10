using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Domain.Requests;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.Infrastructure.Persistence.Repositories;

public sealed class ServiceRequestRepository(
    KcauRsmDbContext dbContext
) : IServiceRequestRepository
{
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
}
