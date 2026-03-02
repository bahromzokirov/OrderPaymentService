using FluentMigrator;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Processors;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderPaymentService.Shared.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace OrderPaymentService.IntegrationTests;

public abstract class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("order_payment_service_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    // Store connection string AFTER container starts
    private string? _connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            // This is called when the host is being built
            // At this point, _connectionString must already be set by InitializeAsync
            if (_connectionString == null)
            {
                throw new InvalidOperationException(
                    "Connection string is not initialized. Ensure InitializeAsync() completed before accessing the factory.");
            }

            // Clear all existing configuration sources to avoid reading appsettings.json with wrong connection string
            config.Sources.Clear();
            
            // Add only the configuration we need for tests
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _connectionString,
                ["ConnectionStrings:Redis"] = "",
                ["Jwt:Secret"] = "ThisIsAVeryLongSecretKeyForTestingPurposesOnly123!",
                ["Jwt:Issuer"] = "OrderPaymentService.Test",
                ["Jwt:Audience"] = "OrderPaymentService.Test",
                ["Jwt:ExpirationMinutes"] = "60",
                ["RateLimiting:PermitLimit"] = "1000000",
                ["RateLimiting:WindowSeconds"] = "1",
                ["RateLimiting:Payment:PermitLimit"] = "1000000",
                ["RateLimiting:Payment:WindowMinutes"] = "1",
                ["RateLimiting:Payment:SegmentsPerWindow"] = "1",
                ["Logging:LogLevel:Default"] = "Warning",
                ["Logging:LogLevel:Microsoft"] = "Warning",
                ["Logging:LogLevel:FluentMigrator"] = "Information"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // This is also called during host build
            // Use the cached connection string
            if (_connectionString == null)
            {
                throw new InvalidOperationException(
                    "Connection string is not initialized. Ensure InitializeAsync() completed before accessing the factory.");
            }

            // Remove existing DbContext registration
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            // Add test database with correct connection string
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_connectionString)
                    .UseSnakeCaseNamingConvention());

            // CRITICAL: Remove ALL FluentMigrator services that were registered with wrong connection string
            services.RemoveAll<IMigrationRunner>();
            services.RemoveAll<IVersionLoader>();
            services.RemoveAll<IMigrationInformationLoader>();
            services.RemoveAll<IProfileLoader>();
            services.RemoveAll<IMigrationProcessor>();
            services.RemoveAll<IProcessorAccessor>();
            
            // Remove FluentMigrator factory registrations
            var fluentMigratorServices = services
                .Where(s => s.ServiceType.Namespace?.StartsWith("FluentMigrator") == true)
                .ToList();
            
            foreach (var service in fluentMigratorServices)
            {
                services.Remove(service);
            }

            // Re-register FluentMigrator with the CORRECT test connection string
            services.AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddPostgres()
                    .WithGlobalConnectionString(_connectionString)
                    .ScanIn(typeof(OrderPaymentService.Shared.Migrations.MigrationRunner).Assembly)
                    .For.Migrations())
                .AddLogging(lb => lb.AddFluentMigratorConsole());

            // CRITICAL: Remove production JWT authentication and replace with test auth
            // This must be done AFTER Program.cs registers authentication
            services.Configure<Microsoft.AspNetCore.Authentication.AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.AuthenticationScheme;
                options.DefaultChallengeScheme = TestAuthHandler.AuthenticationScheme;
                options.DefaultScheme = TestAuthHandler.AuthenticationScheme;
            });
            
            services.AddAuthentication(TestAuthHandler.AuthenticationScheme)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.AuthenticationScheme, options => { });
        });
    }

    public async Task InitializeAsync()
    {
        // Step 1: Start Postgres container FIRST and wait for it to be ready
        await _dbContainer.StartAsync();

        // Step 2: Store connection string AFTER container is started
        _connectionString = _dbContainer.GetConnectionString();

        // Log connection string for debugging (remove in production)
        Console.WriteLine($"Test Database Connection String: {_connectionString}");

        // Step 3: Now it's safe to trigger host creation by accessing Services
        // The host will be built with the correct connection string from Step 2
        using var scope = Services.CreateScope();
        
        // Step 4: Run FluentMigrator migrations
        try
        {
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            Console.WriteLine("Running FluentMigrator migrations...");
            runner.MigrateUp();
            Console.WriteLine("Migrations completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Migration failed: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            throw;
        }
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
        await _dbContainer.DisposeAsync();
    }
}
