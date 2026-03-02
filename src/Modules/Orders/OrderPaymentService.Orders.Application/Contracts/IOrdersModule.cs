using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Orders.Domain.Enums;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Application.Contracts;

public interface IOrdersModule
{
    Task<Result<OrderDto>> GetOrderAsync(Guid orderId, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<OrderDto>> GetOrderForPaymentAsync(Guid orderId, Guid userId, CancellationToken cancellationToken = default);
    Task<Result> MarkOrderAsPaidAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<bool> CanOrderBePaidAsync(Guid orderId, CancellationToken cancellationToken = default);
}

