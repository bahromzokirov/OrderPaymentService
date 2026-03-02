using MediatR;
using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Orders.Domain.Entities;
using OrderPaymentService.Orders.Domain.Repositories;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Application.Commands.CreateOrder;

public class CreateOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IClock clock,
    IIdempotencyService idempotencyService)
    : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // Idempotency check
        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            var cachedResult = await idempotencyService.GetAsync<OrderDto>(
                $"order:{request.IdempotencyKey}", cancellationToken);
            
            if (cachedResult != null)
                return cachedResult; // Implicit conversion to Result<OrderDto>
        }

        var orderResult = Order.Create(
            request.UserId,
            request.Amount,
            request.Currency,
            clock.UtcNow);

        if (orderResult.IsFailure)
            return Result.Failure<OrderDto>(orderResult.Error);

        var order = orderResult.Value;

        await orderRepository.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new OrderDto(
            order.Id,
            order.UserId,
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            order.CreatedAt,
            order.UpdatedAt);

        // Cache for idempotency
        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            await idempotencyService.SetAsync(
                $"order:{request.IdempotencyKey}", 
                dto, 
                TimeSpan.FromHours(24), 
                cancellationToken);
        }

        return dto;
    }
}
