using MediatR;
using OrderPaymentService.Orders.Application.Contracts;
using OrderPaymentService.Payments.Application.Contracts;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Payments.Domain.Entities;
using OrderPaymentService.Payments.Domain.Repositories;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Commands.ConfirmPayment;

/// <summary>
/// Handles payment confirmation with atomic order status update.
/// Uses pessimistic locking to prevent double payment.
/// </summary>
public class ConfirmPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IOrdersModule ordersModule,
    IPaymentGateway paymentGateway,
    IUnitOfWork unitOfWork,
    IClock clock,
    IIdempotencyService idempotencyService)
    : IRequestHandler<ConfirmPaymentCommand, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(ConfirmPaymentCommand request, CancellationToken cancellationToken)
    {
        // Idempotency check
        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            var cached = await idempotencyService.GetAsync<PaymentDto>(
                $"confirm:{request.IdempotencyKey}", cancellationToken);
            
            if (cached != null)
                return cached; // Implicit conversion to Result<PaymentDto>
        }

        // Start transaction for atomic operation
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // Get payment
            var payment = await paymentRepository.GetByIdAndUserIdAsync(
                request.PaymentId, request.UserId, cancellationToken);

            if (payment is null)
                return await RollbackAndFail<PaymentDto>(Error.NotFound("Payment", request.PaymentId), cancellationToken);

            if (!payment.IsPending())
            {
                return await RollbackAndFail<PaymentDto>(
                    Error.Conflict("Payment.AlreadyProcessed", $"Payment already processed with status: {payment.Status}"),
                    cancellationToken);
            }

            // Get order with lock (FOR UPDATE) to prevent race conditions
            var orderResult = await ordersModule.GetOrderForPaymentAsync(
                payment.OrderId, request.UserId, cancellationToken);

            if (orderResult.IsFailure)
                return await RollbackAndFail<PaymentDto>(orderResult.Error, cancellationToken);

            var order = orderResult.Value;

            // Validate order can be paid
            if (order.Status != "Created")
            {
                payment.MarkAsFailed($"Order status is {order.Status}", clock.UtcNow);
                await paymentRepository.UpdateAsync(payment, cancellationToken);
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                
                return Result.Failure<PaymentDto>(
                    Error.Conflict("Payment.OrderNotPayable", $"Order cannot be paid. Status: {order.Status}"));
            }

            // Double-check no successful payment exists
            if (await paymentRepository.HasSuccessfulPaymentAsync(payment.OrderId, cancellationToken))
            {
                payment.MarkAsFailed("Order already has successful payment", clock.UtcNow);
                await paymentRepository.UpdateAsync(payment, cancellationToken);
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                
                return Result.Failure<PaymentDto>(
                    Error.Conflict("Payment.AlreadyPaid", "Order has already been paid"));
            }

            // Process payment through external gateway
            var gatewayResult = await paymentGateway.ProcessPaymentAsync(
                new PaymentGatewayRequest(payment.Id, payment.Amount, order.Currency),
                cancellationToken);

            if (gatewayResult.IsFailure)
            {
                payment.MarkAsFailed(gatewayResult.Error.Message, clock.UtcNow);
                await paymentRepository.UpdateAsync(payment, cancellationToken);
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                
                return Result.Failure<PaymentDto>(gatewayResult.Error);
            }

            var gatewayResponse = gatewayResult.Value;

            if (!gatewayResponse.IsSuccessful)
            {
                payment.MarkAsFailed(gatewayResponse.ErrorMessage ?? "Payment declined", clock.UtcNow);
                await paymentRepository.UpdateAsync(payment, cancellationToken);
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                
                return Result.Failure<PaymentDto>(
                    Error.Validation("Payment.Declined", gatewayResponse.ErrorMessage ?? "Payment declined"));
            }

            // ATOMIC: Mark payment as successful and order as paid
            payment.MarkAsSuccessful(gatewayResponse.TransactionId, clock.UtcNow);
            await paymentRepository.UpdateAsync(payment, cancellationToken);

            var markPaidResult = await ordersModule.MarkOrderAsPaidAsync(payment.OrderId, cancellationToken);
            
            if (markPaidResult.IsFailure)
            {
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result.Failure<PaymentDto>(markPaidResult.Error);
            }

            await unitOfWork.CommitTransactionAsync(cancellationToken);

            var dto = ToDto(payment);

            // Cache for idempotency
            if (!string.IsNullOrEmpty(request.IdempotencyKey))
            {
                await idempotencyService.SetAsync(
                    $"confirm:{request.IdempotencyKey}", dto, TimeSpan.FromHours(24), cancellationToken);
            }

            return dto;
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    private async Task<Result<T>> RollbackAndFail<T>(Error error, CancellationToken cancellationToken)
    {
        await unitOfWork.RollbackTransactionAsync(cancellationToken);
        return Result.Failure<T>(error);
    }

    private static PaymentDto ToDto(Payment payment) => new(
        payment.Id,
        payment.OrderId,
        payment.UserId,
        payment.Amount,
        payment.Status.ToString(),
        payment.ExternalTransactionId,
        payment.FailureReason,
        payment.CreatedAt,
        payment.ProcessedAt);
}
