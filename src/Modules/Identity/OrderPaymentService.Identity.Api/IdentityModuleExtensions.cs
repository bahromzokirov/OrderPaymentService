using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderPaymentService.Identity.Application.Commands.Register;
using OrderPaymentService.Identity.Application.Contracts;
using OrderPaymentService.Identity.Domain.Repositories;
using OrderPaymentService.Identity.Infrastructure.Persistence;
using OrderPaymentService.Identity.Infrastructure.Services;

namespace OrderPaymentService.Identity.Api;

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // MediatR handlers
        services.AddMediatR(cfg => 
            cfg.RegisterServicesFromAssembly(typeof(RegisterCommand).Assembly));

        // Validators
        services.AddValidatorsFromAssembly(typeof(RegisterCommand).Assembly);

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();

        // Services
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();

        return services;
    }
}

