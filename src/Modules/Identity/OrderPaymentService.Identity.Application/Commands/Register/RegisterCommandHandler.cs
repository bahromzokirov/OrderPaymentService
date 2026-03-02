using MediatR;
using OrderPaymentService.Identity.Application.Contracts;
using OrderPaymentService.Identity.Domain.Entities;
using OrderPaymentService.Identity.Domain.Repositories;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Identity.Application.Commands.Register;

public class RegisterCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IClock clock)
    : IRequestHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async Task<Result<RegisterResponse>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        if (await userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
        {
            return Result.Failure<RegisterResponse>(
                Error.Conflict("User.EmailExists", "User with this email already exists"));
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        
        var userResult = User.Create(request.Email, passwordHash, clock.UtcNow);
        
        if (userResult.IsFailure)
            return Result.Failure<RegisterResponse>(userResult.Error);

        var user = userResult.Value;
        
        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterResponse(user.Id, user.Email);
    }
}

