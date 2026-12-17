using KcauRsm.Infrastructure.Identity;
using Microsoft.Extensions.Hosting;

namespace KcauRsm.API;

public sealed class IdentityInitializerHostedService(
    IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var initializer = scope.ServiceProvider
            .GetRequiredService<IdentityInitializer>();

        await initializer.InitializeAsync(cancellationToken);

        if (scope.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            var demoSeeder = scope.ServiceProvider
                .GetRequiredService<DevelopmentDemoRequestSeeder>();
            await demoSeeder.SeedAsync(cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
