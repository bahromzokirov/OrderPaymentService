using MediatR;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Queries.GetPaymentsByOrder;

public record GetPaymentsByOrderQuery(Guid OrderId, Guid UserId) : IRequest<Result<IReadOnlyList<PaymentDto>>>;

