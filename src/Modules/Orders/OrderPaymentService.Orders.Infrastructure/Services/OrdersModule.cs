using OrderPaymentService.Orders.Application.Contracts;
using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Orders.Domain.Repositories;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Infrastructure.Services;

public class OrdersModule(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
    : IOrdersModule
{
    public async Task<Result<OrderDto>> GetOrderAsync(Guid orderId, Guid userId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAndUserIdAsync(orderId, userId, cancellationToken);
        
        if (order is null)
            return Result.Failure<OrderDto>(Error.NotFound("Order", orderId));

        return new OrderDto(
            order.Id,
            order.UserId,
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            order.CreatedAt,
            order.UpdatedAt);
    }

    public async Task<Result<OrderDto>> GetOrderForPaymentAsync(Guid orderId, Guid userId, CancellationToken cancellationToken = default)
    {
        // Use pessimistic lock for payment operations
        var order = await orderRepository.GetByIdForUpdateAsync(orderId, cancellationToken);
        
        if (order is null)
            return Result.Failure<OrderDto>(Error.NotFound("Order", orderId));

        if (order.UserId != userId)
            return Result.Failure<OrderDto>(Error.Forbidden("You can only pay for your own orders"));

        return new OrderDto(
            order.Id,
            order.UserId,
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            order.CreatedAt,
            order.UpdatedAt);
    }

    public async Task<Result> MarkOrderAsPaidAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        
        if (order is null)
            return Result.Failure(Error.NotFound("Order", orderId));

        var result = order.MarkAsPaid(clock.UtcNow);
        
        if (result.IsFailure)
            return result;

        await orderRepository.UpdateAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<bool> CanOrderBePaidAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        return order?.CanBePaid() ?? false;
    }
}

