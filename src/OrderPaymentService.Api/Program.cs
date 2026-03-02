using MediatR;
using OrderPaymentService.Api.Behaviors;
using OrderPaymentService.Api.Middleware;
using OrderPaymentService.Identity.Api;
using OrderPaymentService.Orders.Api;
using OrderPaymentService.Payments.Api;
using OrderPaymentService.Shared.Infrastructure;
using OrderPaymentService.Shared.Migrations;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Database Migrations
var connectionString = builder.Configuration.GetConnectionString("Database") 
    ?? throw new InvalidOperationException("Database connection string not found");
builder.Services.AddDatabaseMigrations(connectionString);

// Shared Infrastructure
builder.Services.AddSharedInfrastructure(builder.Configuration);

// Modules
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddOrdersModule(builder.Configuration);
builder.Services.AddPaymentsModule(builder.Configuration);

// Add validation behavior for MediatR pipeline
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

// API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "OrderPaymentService API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new()
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter JWT token"
    });
    options.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Run database migrations on startup (skip in Test environment - tests handle migrations manually)
if (!app.Environment.IsEnvironment("Test"))
{
    using var scope = app.Services.CreateScope();
    try
    {
        scope.ServiceProvider.MigrateDatabase();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database");
        throw;
    }
}

// Configure pipeline
app.UseExceptionHandling();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

// Skip rate limiting in Test environment to allow integration tests to run without hitting rate limits
if (!app.Environment.IsEnvironment("Test"))
{
    app.UseRateLimiter();
}

// Map module endpoints
app.MapIdentityEndpoints();
app.MapOrdersEndpoints();
app.MapPaymentsEndpoints();

// Health checks
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
