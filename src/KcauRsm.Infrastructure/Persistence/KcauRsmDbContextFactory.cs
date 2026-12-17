using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace KcauRsm.Infrastructure.Persistence;

public sealed class KcauRsmDbContextFactory
    : IDesignTimeDbContextFactory<KcauRsmDbContext>
{
    public KcauRsmDbContext CreateDbContext(string[] args)
    {
        var solutionDirectory = FindSolutionDirectory();
        var apiDirectory = Path.Combine(
            solutionDirectory,
            "src",
            "KcauRsm.API");

        var environment = Environment.GetEnvironmentVariable(
            "ASPNETCORE_ENVIRONMENT") ?? "Development";

        var configurationBuilder = new ConfigurationBuilder()
            .SetBasePath(apiDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true);

        if (string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
            configurationBuilder.AddUserSecrets(
                Assembly.Load("KcauRsm.API"),
                optional: true);

        var configuration = configurationBuilder
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            Environment.GetEnvironmentVariable("KCAURSM_DB_CONNECTION")
            ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set KCAURSM_DB_CONNECTION or configure the API connection string " +
                "before using EF Core design-time commands.");
        }

        var options = new DbContextOptionsBuilder<KcauRsmDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new KcauRsmDbContext(options);
    }

    private static string FindSolutionDirectory()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "KcauRsm.slnx")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate KcauRsm.slnx from the current directory.");
    }
}
