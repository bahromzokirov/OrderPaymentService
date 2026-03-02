using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Contracts;

/// <summary>
/// External payment gateway interface for processing payments
/// </summary>
public interface IPaymentGateway
{
    Task<Result<PaymentGatewayResponse>> ProcessPaymentAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken = default);
}

public record PaymentGatewayRequest(
    Guid PaymentId,
    decimal Amount,
    string Currency);

public record PaymentGatewayResponse(
    string TransactionId,
    bool IsSuccessful,
    string? ErrorMessage = null);

