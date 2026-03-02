using MediatR;
using OrderPaymentService.Orders.Application.Contracts;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Payments.Domain.Repositories;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Queries.GetPaymentsByOrder;

public class GetPaymentsByOrderQueryHandler(
    IPaymentRepository paymentRepository,
    IOrdersModule ordersModule)
    : IRequestHandler<GetPaymentsByOrderQuery, Result<IReadOnlyList<PaymentDto>>>
{
    public async Task<Result<IReadOnlyList<PaymentDto>>> Handle(
        GetPaymentsByOrderQuery request, 
        CancellationToken cancellationToken)
    {
        // Verify user owns the order
        var orderResult = await ordersModule.GetOrderAsync(request.OrderId, request.UserId, cancellationToken);
        
        if (orderResult.IsFailure)
            return Result.Failure<IReadOnlyList<PaymentDto>>(orderResult.Error);

        var payments = await paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);

        var dtos = payments.Select(p => new PaymentDto(
            p.Id,
            p.OrderId,
            p.UserId,
            p.Amount,
            p.Status.ToString(),
            p.ExternalTransactionId,
            p.FailureReason,
            p.CreatedAt,
            p.ProcessedAt)).ToList();

        return dtos;
    }
}

