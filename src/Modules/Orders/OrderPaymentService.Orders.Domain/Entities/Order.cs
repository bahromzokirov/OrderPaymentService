using OrderPaymentService.Orders.Domain.Enums;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Orders.Domain.Entities;

public class Order : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    
    private Order() { }

    private Order(Guid id, Guid userId, decimal amount, string currency, DateTime createdAt)
    {
        Id = id;
        UserId = userId;
        Amount = amount;
        Currency = currency.ToUpperInvariant();
        Status = OrderStatus.Created;
        CreatedAt = createdAt;
    }

    public static Result<Order> Create(Guid userId, decimal amount, string currency, DateTime createdAt)
    {
        if (userId == Guid.Empty)
            return Result.Failure<Order>(Error.Validation("Order.InvalidUserId", "User ID is required"));

        if (amount <= 0)
            return Result.Failure<Order>(Error.Validation("Order.InvalidAmount", "Amount must be greater than zero"));

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            return Result.Failure<Order>(Error.Validation("Order.InvalidCurrency", "Currency must be a 3-letter ISO code"));

        var order = new Order(Guid.NewGuid(), userId, amount, currency, createdAt);
        
        order.AddDomainEvent(new OrderCreatedEvent(order.Id, order.UserId, order.Amount, order.Currency));
        
        return order;
    }

    public Result MarkAsPaid(DateTime updatedAt)
    {
        if (Status != OrderStatus.Created)
            return Result.Failure(Error.Conflict("Order.CannotPay", $"Order cannot be paid. Current status: {Status}"));

        Status = OrderStatus.Paid;
        UpdatedAt = updatedAt;
        
        AddDomainEvent(new OrderPaidEvent(Id, UserId, Amount, Currency));
        
        return Result.Success();
    }

    public Result Cancel(DateTime updatedAt)
    {
        if (Status == OrderStatus.Paid)
            return Result.Failure(Error.Conflict("Order.CannotCancel", "Paid orders cannot be cancelled"));

        if (Status == OrderStatus.Cancelled)
            return Result.Failure(Error.Conflict("Order.AlreadyCancelled", "Order is already cancelled"));

        Status = OrderStatus.Cancelled;
        UpdatedAt = updatedAt;
        
        AddDomainEvent(new OrderCancelledEvent(Id, UserId));
        
        return Result.Success();
    }

    public bool CanBePaid() => Status == OrderStatus.Created;
}

public record OrderCreatedEvent(Guid OrderId, Guid UserId, decimal Amount, string Currency) : DomainEvent;
public record OrderPaidEvent(Guid OrderId, Guid UserId, decimal Amount, string Currency) : DomainEvent;
public record OrderCancelledEvent(Guid OrderId, Guid UserId) : DomainEvent;

