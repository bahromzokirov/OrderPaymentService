using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderPaymentService.Orders.Application.Commands.CreateOrder;
using OrderPaymentService.Orders.Application.Contracts;
using OrderPaymentService.Orders.Domain.Repositories;
using OrderPaymentService.Orders.Infrastructure.Persistence;
using OrderPaymentService.Orders.Infrastructure.Services;

namespace OrderPaymentService.Orders.Api;

public static class OrdersModuleExtensions
{
    public static IServiceCollection AddOrdersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // MediatR handlers
        services.AddMediatR(cfg => 
            cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommand).Assembly));

        // Validators
        services.AddValidatorsFromAssembly(typeof(CreateOrderCommand).Assembly);

        // Repositories
        services.AddScoped<IOrderRepository, OrderRepository>();

        // Module facade
        services.AddScoped<IOrdersModule, OrdersModule>();

        return services;
    }
}

