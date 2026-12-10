using KcauRsm.Application.Common.Persistence;
using KcauRsm.Domain.Categories;

namespace KcauRsm.Application.Categories.GetActiveCategories;

public sealed class GetActiveCategoriesHandler(
    IServiceCategoryRepository categories)
{
    public Task<IReadOnlyList<ServiceCategory>> HandleAsync(
        GetActiveCategoriesQuery query,
        CancellationToken cancellationToken = default)
    {
        return categories.GetActiveAsync(cancellationToken);
    }
}
