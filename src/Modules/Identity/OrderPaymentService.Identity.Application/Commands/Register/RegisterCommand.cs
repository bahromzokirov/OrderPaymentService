using MediatR;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Identity.Application.Commands.Register;

public record RegisterCommand(string Email, string Password) : IRequest<Result<RegisterResponse>>;

public record RegisterResponse(Guid UserId, string Email);

