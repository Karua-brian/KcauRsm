using KcauRsm.Application.Categories.GetActiveCategories;
using KcauRsm.Application.Requests.SubmitRequest;
using KcauRsm.Application.Requests.TrackRequest;
using KcauRsm.Application.Requests.StaffProcessing;
using KcauRsm.Application.Admin.Dashboard;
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
        services.AddScoped<GetStaffRequestQueueHandler>();
        services.AddScoped<ProcessStaffRequestHandler>();
        services.AddScoped<GetAdminDashboardHandler>();

        return services;
    }
}
