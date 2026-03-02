using MediatR;
using OrderPaymentService.Identity.Application.Contracts;
using OrderPaymentService.Identity.Domain.Repositories;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Identity.Application.Commands.Login;

public class LoginCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtService jwtService,
    IUnitOfWork unitOfWork,
    IClock clock)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        
        if (user is null)
        {
            return Result.Failure<LoginResponse>(
                Error.Unauthorized("Invalid email or password"));
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result.Failure<LoginResponse>(
                Error.Unauthorized("Invalid email or password"));
        }

        user.RecordLogin(clock.UtcNow);
        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = jwtService.GenerateToken(user.Id, user.Email);
        var expiresAt = clock.UtcNow.AddHours(1);

        return new LoginResponse(token, expiresAt);
    }
}

