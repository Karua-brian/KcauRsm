using KcauRsm.Application.Categories.GetActiveCategories;
using KcauRsm.Application.Common.Persistence;
using KcauRsm.Domain.Categories;

namespace KcauRsm.ApplicationTests.Categories;

public sealed class GetActiveCategoriesHandlerTests
{
    [Fact]
    public async Task HandleAsync_returns_categories_from_repository()
    {
        var expected = new List<ServiceCategory>
        {
            ServiceCategory.Create("Finance"),
            ServiceCategory.Create("IT Support")
        };
        var repository = new FakeCategoryRepository(expected);
        var handler = new GetActiveCategoriesHandler(repository);

        var result = await handler.HandleAsync(new GetActiveCategoriesQuery());

        Assert.Equal(expected, result);
        Assert.Equal(1, repository.GetActiveCallCount);
    }

    private sealed class FakeCategoryRepository(
        IReadOnlyList<ServiceCategory> activeCategories)
        : IServiceCategoryRepository
    {
        public int GetActiveCallCount { get; private set; }

        public Task<bool> IsActiveAsync(
            Guid categoryId,
            CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<IReadOnlyList<ServiceCategory>> GetActiveAsync(
            CancellationToken cancellationToken)
        {
            GetActiveCallCount++;
            return Task.FromResult(activeCategories);
        }
    }
}
