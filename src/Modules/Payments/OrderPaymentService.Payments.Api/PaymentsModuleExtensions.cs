using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using OrderPaymentService.Payments.Application.Commands.CreatePayment;
using OrderPaymentService.Payments.Application.Contracts;
using OrderPaymentService.Payments.Domain.Repositories;
using OrderPaymentService.Payments.Infrastructure.Persistence;
using OrderPaymentService.Payments.Infrastructure.Services;
using Polly;

namespace OrderPaymentService.Payments.Api;

public static class PaymentsModuleExtensions
{
    public static IServiceCollection AddPaymentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // MediatR handlers
        services.AddMediatR(cfg => 
            cfg.RegisterServicesFromAssembly(typeof(CreatePaymentCommand).Assembly));

        // Validators
        services.AddValidatorsFromAssembly(typeof(CreatePaymentCommand).Assembly);

        // Repositories
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        // Payment Gateway
        var gatewayUrl = configuration["PaymentGateway:BaseUrl"];
        
        if (string.IsNullOrEmpty(gatewayUrl))
        {
            // Use mock gateway for development
            services.AddScoped<IPaymentGateway, MockPaymentGateway>();
        }
        else
        {
            // Read configuration values
            var timeoutSeconds = configuration.GetValue("PaymentGateway:TimeoutSeconds", 10);
            var maxRetryAttempts = configuration.GetValue("PaymentGateway:Retry:MaxAttempts", 3);
            var retryDelayMs = configuration.GetValue("PaymentGateway:Retry:DelayMilliseconds", 500);
            var failureRatio = configuration.GetValue("PaymentGateway:CircuitBreaker:FailureRatio", 0.5);
            var samplingDurationSeconds = configuration.GetValue("PaymentGateway:CircuitBreaker:SamplingDurationSeconds", 30);
            var minimumThroughput = configuration.GetValue("PaymentGateway:CircuitBreaker:MinimumThroughput", 10);
            var breakDurationSeconds = configuration.GetValue("PaymentGateway:CircuitBreaker:BreakDurationSeconds", 30);

            // Use real HTTP gateway with resilience
            services.AddHttpClient<IPaymentGateway, HttpPaymentGateway>(client =>
            {
                client.BaseAddress = new Uri(gatewayUrl);
                client.Timeout = TimeSpan.FromSeconds(timeoutSeconds + 5); // Overall timeout > per-request timeout
            })
            .AddResilienceHandler("payment-gateway", builder =>
            {
                // Timeout per request
                builder.AddTimeout(TimeSpan.FromSeconds(timeoutSeconds));

                // Retry with exponential backoff
                builder.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = maxRetryAttempts,
                    Delay = TimeSpan.FromMilliseconds(retryDelayMs),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldHandle = args => ValueTask.FromResult(
                        args.Outcome.Exception is HttpRequestException ||
                        (args.Outcome.Result?.StatusCode is >= System.Net.HttpStatusCode.InternalServerError))
                });

                // Circuit breaker
                builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = failureRatio,
                    SamplingDuration = TimeSpan.FromSeconds(samplingDurationSeconds),
                    MinimumThroughput = minimumThroughput,
                    BreakDuration = TimeSpan.FromSeconds(breakDurationSeconds)
                });
            });
        }

        return services;
    }
}
