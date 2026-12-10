using KcauRsm.Application.Categories.GetActiveCategories;
using KcauRsm.Application.Requests.SubmitRequest;
using KcauRsm.Application.Requests.TrackRequest;
using Microsoft.Extensions.DependencyInjection;

namespace KcauRsm.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<SubmitRequestHandler>();
        services.AddScoped<TrackRequestHandler>();
        services.AddScoped<GetActiveCategoriesHandler>();

        return services;
    }
}
