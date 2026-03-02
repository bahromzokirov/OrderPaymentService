using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace OrderPaymentService.Shared.Migrations;

public static class MigrationRunner
{
    public static IServiceCollection AddDatabaseMigrations(
        this IServiceCollection services, 
        string connectionString)
    {
        services.AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(MigrationRunner).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole());

        return services;
    }

    public static void MigrateDatabase(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<IMigrationRunner>>();

        try
        {
            logger.LogInformation("Starting database migration...");
            runner.MigrateUp();
            logger.LogInformation("Database migration completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database migration failed");
            throw;
        }
    }

    public static void RollbackDatabase(this IServiceProvider serviceProvider, long targetVersion = 0)
    {
        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<IMigrationRunner>>();

        try
        {
            logger.LogInformation("Rolling back database to version {Version}...", targetVersion);
            runner.MigrateDown(targetVersion);
            logger.LogInformation("Database rollback completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database rollback failed");
            throw;
        }
    }
}

