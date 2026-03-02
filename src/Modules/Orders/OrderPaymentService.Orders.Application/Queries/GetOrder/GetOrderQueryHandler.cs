using MediatR;
using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Orders.Domain.Repositories;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Application.Queries.GetOrder;

public class GetOrderQueryHandler(IOrderRepository orderRepository) : IRequestHandler<GetOrderQuery, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAndUserIdAsync(
            request.OrderId, 
            request.UserId, 
            cancellationToken);

        if (order is null)
            return Result.Failure<OrderDto>(Error.NotFound("Order", request.OrderId));

        return new OrderDto(
            order.Id,
            order.UserId,
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            order.CreatedAt,
            order.UpdatedAt);
    }
}

