using FluentAssertions;
using OrderPaymentService.Orders.Domain.Entities;
using OrderPaymentService.Orders.Domain.Enums;
using Xunit;

namespace OrderPaymentService.UnitTests.Domain;

public class OrderTests
{
    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var amount = 100.50m;
        var currency = "USD";
        var createdAt = DateTime.UtcNow;

        // Act
        var result = Order.Create(userId, amount, currency, createdAt);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.UserId.Should().Be(userId);
        result.Value.Amount.Should().Be(amount);
        result.Value.Currency.Should().Be("USD");
        result.Value.Status.Should().Be(OrderStatus.Created);
        result.Value.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Create_WithZeroAmount_ShouldFail()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var result = Order.Create(userId, 0, "USD", DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("InvalidAmount");
    }

    [Fact]
    public void Create_WithInvalidCurrency_ShouldFail()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var result = Order.Create(userId, 100, "INVALID", DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("InvalidCurrency");
    }

    [Fact]
    public void MarkAsPaid_WhenCreated_ShouldSucceed()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid(), 100, "USD", DateTime.UtcNow).Value;
        order.ClearDomainEvents();

        // Act
        var result = order.MarkAsPaid(DateTime.UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Paid);
        order.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void MarkAsPaid_WhenAlreadyPaid_ShouldFail()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid(), 100, "USD", DateTime.UtcNow).Value;
        order.MarkAsPaid(DateTime.UtcNow);

        // Act
        var result = order.MarkAsPaid(DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("CannotPay");
    }

    [Fact]
    public void Cancel_WhenCreated_ShouldSucceed()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid(), 100, "USD", DateTime.UtcNow).Value;

        // Act
        var result = order.Cancel(DateTime.UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_WhenPaid_ShouldFail()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid(), 100, "USD", DateTime.UtcNow).Value;
        order.MarkAsPaid(DateTime.UtcNow);

        // Act
        var result = order.Cancel(DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("CannotCancel");
    }

    [Fact]
    public void CanBePaid_WhenCreated_ShouldReturnTrue()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid(), 100, "USD", DateTime.UtcNow).Value;

        // Act & Assert
        order.CanBePaid().Should().BeTrue();
    }

    [Fact]
    public void CanBePaid_WhenPaid_ShouldReturnFalse()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid(), 100, "USD", DateTime.UtcNow).Value;
        order.MarkAsPaid(DateTime.UtcNow);

        // Act & Assert
        order.CanBePaid().Should().BeFalse();
    }
}
