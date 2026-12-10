using KcauRsm.Domain.Categories;
using KcauRsm.Infrastructure.Persistence;
using KcauRsm.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KcauRsm.InfrastructureTests.Persistence;

public sealed class ServiceCategoryRepositoryTests
{
    [Fact]
    public async Task GetActiveAsync_returns_active_categories_alphabetically()
    {
        await using var dbContext = CreateDbContext();
        dbContext.ServiceCategories.AddRange(
            ServiceCategory.Create("Student Support"),
            ServiceCategory.Create("Finance"),
            ServiceCategory.Create("IT Support"));
        await dbContext.SaveChangesAsync();

        var repository = new ServiceCategoryRepository(dbContext);

        var result = await repository.GetActiveAsync(CancellationToken.None);

        Assert.Equal(
            ["Finance", "IT Support", "Student Support"],
            result.Select(category => category.Name));
    }

    [Fact]
    public async Task GetActiveAsync_excludes_inactive_categories()
    {
        await using var dbContext = CreateDbContext();
        var inactive = ServiceCategory.Create("Inactive");
        inactive.Deactivate();
        dbContext.ServiceCategories.AddRange(
            ServiceCategory.Create("Active"),
            inactive);
        await dbContext.SaveChangesAsync();

        var repository = new ServiceCategoryRepository(dbContext);

        var result = await repository.GetActiveAsync(CancellationToken.None);

        var category = Assert.Single(result);
        Assert.Equal("Active", category.Name);
    }

    [Fact]
    public async Task GetActiveAsync_returns_empty_list_when_no_active_categories_exist()
    {
        await using var dbContext = CreateDbContext();
        var inactive = ServiceCategory.Create("Inactive");
        inactive.Deactivate();
        dbContext.ServiceCategories.Add(inactive);
        await dbContext.SaveChangesAsync();

        var repository = new ServiceCategoryRepository(dbContext);

        var result = await repository.GetActiveAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    private static KcauRsmDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<KcauRsmDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new KcauRsmDbContext(options);
    }
}
