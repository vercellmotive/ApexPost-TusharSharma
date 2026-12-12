using ApexPost.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace ApexPost.Web.Configuration;

// Development convenience only: enabled by Database:SeedOnStartup, and it never creates or migrates the schema.
//
// SEC-06 (Week 6): the seed creates 20 staff accounts whose passwords follow a pattern published in README.md and the
// Postman collection, including Administrators. They are fictional demo accounts, but in any other environment they
// would be well-known credentials. The setting alone was the only guard, so one wrong appsettings or environment
// variable would have seeded them into a real database. Seeding now also requires the Development environment, and
// a refusal is logged as a warning.
public sealed class DatabaseSeedingHostedService(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<DatabaseSeedingHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Database:SeedOnStartup"))
        {
            return;
        }

        if (!environment.IsDevelopment())
        {
            logger.LogWarning(
                "Database:SeedOnStartup is true in the {Environment} environment. Seeding was refused: the demo staff accounts have published passwords and run only in Development.",
                environment.EnvironmentName);
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var seeded = await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(cancellationToken);
            logger.LogInformation("Database seeding {Outcome}.", seeded ? "completed" : "skipped because data already exists");
        }
        catch (Exception exception) when (exception is SqlException or InvalidOperationException)
        {
            logger.LogError(exception, "Database seeding failed. Set the connection string and run dotnet ef database update; see README.md.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
