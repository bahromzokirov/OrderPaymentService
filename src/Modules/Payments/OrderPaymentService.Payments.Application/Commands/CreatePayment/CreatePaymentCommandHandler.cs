using MediatR;
using OrderPaymentService.Orders.Application.Contracts;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Payments.Domain.Entities;
using OrderPaymentService.Payments.Domain.Repositories;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Commands.CreatePayment;

public class CreatePaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IOrdersModule ordersModule,
    IUnitOfWork unitOfWork,
    IClock clock,
    IIdempotencyService idempotencyService)
    : IRequestHandler<CreatePaymentCommand, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        // Prod-style idempotency: use a deterministic cache key per operation
        var cacheKey = $"payment:create:{request.IdempotencyKey}";

        var cached = await idempotencyService.GetAsync<PaymentDto>(cacheKey, cancellationToken);
        if (cached != null)
            return cached; // Implicit conversion to Result<PaymentDto>

        // DB-level idempotency safety net
        var existingPayment = await paymentRepository.GetByIdempotencyKeyAsync(
            request.IdempotencyKey, cancellationToken);

        if (existingPayment != null)
        {
            var dtoExisting = ToDto(existingPayment);
            await idempotencyService.SetAsync(cacheKey, dtoExisting, TimeSpan.FromHours(24), cancellationToken);
            return dtoExisting; // Implicit conversion to Result<PaymentDto>
        }

        // Get order and validate ownership
        var orderResult = await ordersModule.GetOrderAsync(request.OrderId, request.UserId, cancellationToken);
        
        if (orderResult.IsFailure)
            return Result.Failure<PaymentDto>(orderResult.Error);

        var order = orderResult.Value;

        // Check if order can be paid
        if (order.Status != "Created")
        {
            return Result.Failure<PaymentDto>(
                Error.Conflict("Payment.OrderNotPayable", $"Order cannot be paid. Current status: {order.Status}"));
        }

        // Check for existing successful payment
        if (await paymentRepository.HasSuccessfulPaymentAsync(request.OrderId, cancellationToken))
        {
            return Result.Failure<PaymentDto>(
                Error.Conflict("Payment.AlreadyPaid", "Order has already been paid"));
        }

        // Create payment
        var paymentResult = Payment.Create(
            request.OrderId,
            request.UserId,
            order.Amount,
            request.IdempotencyKey,
            clock.UtcNow);

        if (paymentResult.IsFailure)
            return Result.Failure<PaymentDto>(paymentResult.Error);

        var payment = paymentResult.Value;

        await paymentRepository.AddAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = ToDto(payment);

        // Cache the result to make the operation idempotent across retries/timeouts
        await idempotencyService.SetAsync(cacheKey, dto, TimeSpan.FromHours(24), cancellationToken);

        return dto;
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
