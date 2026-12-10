using KcauRsm.Application.Common.Persistence;
using KcauRsm.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.Infrastructure.Persistence.Repositories;

public sealed class ServiceCategoryRepository(
    KcauRsmDbContext dbContext
) : IServiceCategoryRepository
{
    public  Task<bool> IsActiveAsync(
        Guid categoryId,
        CancellationToken cancellationToken
    )
    {
        return dbContext.ServiceCategories.AnyAsync(
            category => category.Id == categoryId
                        && category.IsActive,
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<ServiceCategory>>
        GetActiveAsync(CancellationToken cancellationToken)
    {
        return await dbContext.ServiceCategories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
    }
}
