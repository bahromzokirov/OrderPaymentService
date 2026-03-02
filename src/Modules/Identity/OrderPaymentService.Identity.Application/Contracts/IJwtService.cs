namespace OrderPaymentService.Identity.Application.Contracts;

public interface IJwtService
{
    string GenerateToken(Guid userId, string email);
}

