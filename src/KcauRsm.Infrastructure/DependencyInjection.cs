using KcauRsm.Application.Common.Persistence;
using KcauRsm.Application.Common.Services;
using KcauRsm.Infrastructure.Persistence;
using KcauRsm.Infrastructure.Persistence.Repositories;
using KcauRsm.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<KcauRsmDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IServiceRequestRepository, ServiceRequestRepository>();
        services.AddScoped<IServiceCategoryRepository, ServiceCategoryRepository>();
        services.AddScoped<IRequestReferenceGenerator, RequestReferenceGenerator>();

        return services;
    }
}
