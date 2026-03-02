using FluentAssertions;
using OrderPaymentService.Payments.Domain.Entities;
using OrderPaymentService.Payments.Domain.Enums;
using Xunit;

namespace OrderPaymentService.UnitTests.Domain;

public class PaymentTests
{
    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var amount = 100.50m;
        var idempotencyKey = "test-key";
        var createdAt = DateTime.UtcNow;

        // Act
        var result = Payment.Create(orderId, userId, amount, idempotencyKey, createdAt);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.OrderId.Should().Be(orderId);
        result.Value.UserId.Should().Be(userId);
        result.Value.Amount.Should().Be(amount);
        result.Value.Status.Should().Be(PaymentStatus.Pending);
        result.Value.IdempotencyKey.Should().Be(idempotencyKey);
        result.Value.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Create_WithZeroAmount_ShouldFail()
    {
        // Act
        var result = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 0, "test-key-123", DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("InvalidAmount");
    }

    [Fact]
    public void Create_WithNullIdempotencyKey_ShouldFail()
    {
        // Act
        var result = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, null!, DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("MissingIdempotencyKey");
    }

    [Fact]
    public void Create_WithEmptyIdempotencyKey_ShouldFail()
    {
        // Act
        var result = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, "", DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("MissingIdempotencyKey");
    }

    [Fact]
    public void MarkAsSuccessful_WhenPending_ShouldSucceed()
    {
        // Arrange
        var payment = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, "2b1a0914-7e78-4cbe-b02d-ccc500c5465b", DateTime.UtcNow).Value;
        payment.ClearDomainEvents();
        var transactionId = "TXN-123";

        // Act
        var result = payment.MarkAsSuccessful(transactionId, DateTime.UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Successful);
        payment.ExternalTransactionId.Should().Be(transactionId);
        payment.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void MarkAsSuccessful_WhenAlreadyProcessed_ShouldFail()
    {
        // Arrange
        var payment = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, "2b1a0914-7e78-4cbe-b02d-ccc500c5465b", DateTime.UtcNow).Value;
        payment.MarkAsSuccessful("TXN-123", DateTime.UtcNow);

        // Act
        var result = payment.MarkAsSuccessful("TXN-456", DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("AlreadyProcessed");
    }

    [Fact]
    public void MarkAsFailed_WhenPending_ShouldSucceed()
    {
        // Arrange
        var payment = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, "2b1a0914-7e78-4cbe-b02d-ccc500c5465b", DateTime.UtcNow).Value;
        payment.ClearDomainEvents();
        var failureReason = "Insufficient funds";

        // Act
        var result = payment.MarkAsFailed(failureReason, DateTime.UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.FailureReason.Should().Be(failureReason);
        payment.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void IsPending_WhenPending_ShouldReturnTrue()
    {
        // Arrange
        var payment = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, "2b1a0914-7e78-4cbe-b02d-ccc500c5465b", DateTime.UtcNow).Value;

        // Act & Assert
        payment.IsPending().Should().BeTrue();
    }

    [Fact]
    public void IsPending_WhenSuccessful_ShouldReturnFalse()
    {
        // Arrange
        var payment = Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100, "2b1a0914-7e78-4cbe-b02d-ccc500c5465b", DateTime.UtcNow).Value;
        payment.MarkAsSuccessful("TXN-123", DateTime.UtcNow);

        // Act & Assert
        payment.IsPending().Should().BeFalse();
    }
}
