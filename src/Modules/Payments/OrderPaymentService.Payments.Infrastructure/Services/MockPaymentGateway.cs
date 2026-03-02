using Microsoft.Extensions.Logging;
using OrderPaymentService.Payments.Application.Contracts;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Infrastructure.Services;

/// <summary>
/// Mock payment gateway for development/testing.
/// In production, this would call an actual payment provider API.
/// </summary>
public class MockPaymentGateway(ILogger<MockPaymentGateway> logger) : IPaymentGateway
{
    private static readonly Random Random = new();

    public async Task<Result<PaymentGatewayResponse>> ProcessPaymentAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Processing payment {PaymentId} for amount {Amount} {Currency}",
            request.PaymentId, request.Amount, request.Currency);

        // Simulate network latency
        await Task.Delay(Random.Next(100, 500), cancellationToken);

        // Simulate 90% success rate
        var isSuccessful = Random.NextDouble() < 0.9;

        if (isSuccessful)
        {
            var transactionId = $"TXN-{Guid.NewGuid():N}".ToUpperInvariant()[..20];
            
            logger.LogInformation(
                "Payment {PaymentId} successful. TransactionId: {TransactionId}",
                request.PaymentId, transactionId);

            return new PaymentGatewayResponse(transactionId, true);
        }

        var errorMessages = new[]
        {
            "Insufficient funds",
            "Card declined",
            "Invalid card number",
            "Transaction limit exceeded"
        };

        var errorMessage = errorMessages[Random.Next(errorMessages.Length)];
        
        logger.LogWarning(
            "Payment {PaymentId} failed: {ErrorMessage}",
            request.PaymentId, errorMessage);

        return new PaymentGatewayResponse(string.Empty, false, errorMessage);
    }
}

