using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OrderPaymentService.Payments.Application.Contracts;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Infrastructure.Services;

/// <summary>
/// Real payment gateway implementation with resilience patterns.
/// Uses Polly for retry, circuit breaker, and timeout.
/// </summary>
public class HttpPaymentGateway(HttpClient httpClient, ILogger<HttpPaymentGateway> logger) : IPaymentGateway
{
    public async Task<Result<PaymentGatewayResponse>> ProcessPaymentAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation(
                "Sending payment request to gateway. PaymentId: {PaymentId}, Amount: {Amount}",
                request.PaymentId, request.Amount);

            var response = await httpClient.PostAsJsonAsync(
                "/api/process",
                new
                {
                    paymentId = request.PaymentId,
                    amount = request.Amount,
                    currency = request.Currency
                },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogError(
                    "Payment gateway returned error. StatusCode: {StatusCode}, Content: {Content}",
                    response.StatusCode, errorContent);

                return Result.Failure<PaymentGatewayResponse>(
                    Error.Validation("PaymentGateway.Error", $"Gateway error: {response.StatusCode}"));
            }

            var result = await response.Content.ReadFromJsonAsync<GatewayResponseDto>(cancellationToken);

            if (result is null)
            {
                return Result.Failure<PaymentGatewayResponse>(
                    Error.Validation("PaymentGateway.InvalidResponse", "Invalid response from payment gateway"));
            }

            return new PaymentGatewayResponse(
                result.TransactionId ?? string.Empty,
                result.Success,
                result.ErrorMessage);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "HTTP error while processing payment {PaymentId}", request.PaymentId);
            return Result.Failure<PaymentGatewayResponse>(
                Error.Validation("PaymentGateway.NetworkError", "Payment gateway is unavailable"));
        }
        catch (TaskCanceledException ex) when (ex.CancellationToken != cancellationToken)
        {
            logger.LogError(ex, "Timeout while processing payment {PaymentId}", request.PaymentId);
            return Result.Failure<PaymentGatewayResponse>(
                Error.Validation("PaymentGateway.Timeout", "Payment gateway timeout"));
        }
    }

    private record GatewayResponseDto(
        string? TransactionId,
        bool Success,
        string? ErrorMessage);
}

