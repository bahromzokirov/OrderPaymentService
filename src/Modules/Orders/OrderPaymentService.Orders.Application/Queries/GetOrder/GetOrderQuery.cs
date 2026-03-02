using MediatR;
using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Application.Queries.GetOrder;

public record GetOrderQuery(Guid OrderId, Guid UserId) : IRequest<Result<OrderDto>>;

