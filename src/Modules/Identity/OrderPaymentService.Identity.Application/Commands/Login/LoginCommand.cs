using MediatR;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Identity.Application.Commands.Login;

public record LoginCommand(string Email, string Password) : IRequest<Result<LoginResponse>>;

public record LoginResponse(string AccessToken, DateTime ExpiresAt);

