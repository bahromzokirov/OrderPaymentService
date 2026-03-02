using MediatR;
using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Application.Commands.CreateOrder;

public record CreateOrderCommand(
    Guid UserId,
    decimal Amount,
    string Currency,
    string IdempotencyKey) : IRequest<Result<OrderDto>>;
