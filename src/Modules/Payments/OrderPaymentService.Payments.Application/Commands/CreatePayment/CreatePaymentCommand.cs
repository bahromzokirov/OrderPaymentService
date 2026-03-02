using MediatR;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Commands.CreatePayment;

public record CreatePaymentCommand(
    Guid OrderId,
    Guid UserId,
    string IdempotencyKey) : IRequest<Result<PaymentDto>>;
