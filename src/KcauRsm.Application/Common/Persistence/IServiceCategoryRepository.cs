
using KcauRsm.Domain.Categories;

namespace KcauRsm.Application.Common.Persistence;

public interface IServiceCategoryRepository
{
    Task<bool> IsActiveAsync(
        Guid categoryId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ServiceCategory>> GetActiveAsync(
        CancellationToken cancellationToken);
}
