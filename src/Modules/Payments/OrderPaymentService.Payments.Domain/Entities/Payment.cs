using OrderPaymentService.Payments.Domain.Enums;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Payments.Domain.Entities;

public class Payment : AggregateRoot<Guid>
{
    public Guid OrderId { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string IdempotencyKey { get; private set; } = null!;
    public string? ExternalTransactionId { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }

    private Payment() { }

    private Payment(
        Guid id,
        Guid orderId,
        Guid userId,
        decimal amount,
        string idempotencyKey,
        DateTime createdAt)
    {
        Id = id;
        OrderId = orderId;
        UserId = userId;
        Amount = amount;
        Status = PaymentStatus.Pending;
        IdempotencyKey = idempotencyKey;
        CreatedAt = createdAt;
    }

    public static Result<Payment> Create(
        Guid orderId,
        Guid userId,
        decimal amount,
        string idempotencyKey,
        DateTime createdAt)
    {
        if (orderId == Guid.Empty)
            return Result.Failure<Payment>(Error.Validation("Payment.InvalidOrderId", "Order ID is required"));

        if (userId == Guid.Empty)
            return Result.Failure<Payment>(Error.Validation("Payment.InvalidUserId", "User ID is required"));

        if (amount <= 0)
            return Result.Failure<Payment>(Error.Validation("Payment.InvalidAmount", "Amount must be greater than zero"));

        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return Result.Failure<Payment>(Error.Validation("Payment.MissingIdempotencyKey", "IdempotencyKey is required"));

        var payment = new Payment(Guid.NewGuid(), orderId, userId, amount, idempotencyKey, createdAt);
        
        payment.AddDomainEvent(new PaymentCreatedEvent(payment.Id, payment.OrderId, payment.UserId, payment.Amount));
        
        return payment;
    }

    public Result MarkAsSuccessful(string? externalTransactionId, DateTime processedAt)
    {
        if (Status != PaymentStatus.Pending)
            return Result.Failure(Error.Conflict("Payment.AlreadyProcessed", $"Payment already processed with status: {Status}"));

        Status = PaymentStatus.Successful;
        ExternalTransactionId = externalTransactionId;
        ProcessedAt = processedAt;
        
        AddDomainEvent(new PaymentSucceededEvent(Id, OrderId, UserId, Amount));
        
        return Result.Success();
    }

    public Result MarkAsFailed(string failureReason, DateTime processedAt)
    {
        if (Status != PaymentStatus.Pending)
            return Result.Failure(Error.Conflict("Payment.AlreadyProcessed", $"Payment already processed with status: {Status}"));

        Status = PaymentStatus.Failed;
        FailureReason = failureReason;
        ProcessedAt = processedAt;
        
        AddDomainEvent(new PaymentFailedEvent(Id, OrderId, UserId, failureReason));
        
        return Result.Success();
    }

    public bool IsPending() => Status == PaymentStatus.Pending;
}

public record PaymentCreatedEvent(Guid PaymentId, Guid OrderId, Guid UserId, decimal Amount) : DomainEvent;
public record PaymentSucceededEvent(Guid PaymentId, Guid OrderId, Guid UserId, decimal Amount) : DomainEvent;
public record PaymentFailedEvent(Guid PaymentId, Guid OrderId, Guid UserId, string Reason) : DomainEvent;
