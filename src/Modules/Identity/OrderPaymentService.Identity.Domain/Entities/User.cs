using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Identity.Domain.Entities;

public class User : AggregateRoot<Guid>
{
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }

    private User() { }

    private User(Guid id, string email, string passwordHash, DateTime createdAt)
    {
        Id = id;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public static Result<User> Create(string email, string passwordHash, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure<User>(Error.Validation("User.EmptyEmail", "Email is required"));

        if (!email.Contains('@'))
            return Result.Failure<User>(Error.Validation("User.InvalidEmail", "Email format is invalid"));

        if (string.IsNullOrWhiteSpace(passwordHash))
            return Result.Failure<User>(Error.Validation("User.EmptyPassword", "Password is required"));

        var user = new User(Guid.NewGuid(), email.ToLowerInvariant(), passwordHash, createdAt);
        
        user.AddDomainEvent(new UserCreatedEvent(user.Id, user.Email));
        
        return user;
    }

    public void RecordLogin(DateTime loginTime)
    {
        LastLoginAt = loginTime;
    }
}

public record UserCreatedEvent(Guid UserId, string Email) : DomainEvent;

