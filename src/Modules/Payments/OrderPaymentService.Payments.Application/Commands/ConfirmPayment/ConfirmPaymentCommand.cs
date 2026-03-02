using MediatR;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Application.Commands.ConfirmPayment;

public record ConfirmPaymentCommand(
    Guid PaymentId,
    Guid UserId,
    string IdempotencyKey) : IRequest<Result<PaymentDto>>;
