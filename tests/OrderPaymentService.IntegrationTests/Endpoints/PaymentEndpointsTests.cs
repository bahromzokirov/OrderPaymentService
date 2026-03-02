using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace OrderPaymentService.IntegrationTests.Endpoints;

public class PaymentEndpointsTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;

    public PaymentEndpointsTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateAuthenticatedClient(Guid? userId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "test-token");
        
        if (userId.HasValue)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserIdHeader, userId.Value.ToString());
        }
        
        return client;
    }

    private async Task<Guid> CreateOrderAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/orders", new { Amount = 100m, Currency = "USD" });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>();
        return order!.Id;
    }

    [Fact]
    public async Task CreatePayment_WithIdempotencyKey_ShouldReturnCreated()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());

        // Act
        var response = await client.PostAsync($"/api/orders/{orderId}/payments", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var payment = await response.Content.ReadFromJsonAsync<PaymentResponse>();
        payment.Should().NotBeNull();
        payment!.OrderId.Should().Be(orderId);
        payment.Status.Should().Be("Pending");
    }

    [Fact]
    public async Task CreatePayment_WithoutIdempotencyKey_ShouldReturnBadRequest()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);
        // No Idempotency-Key header

        // Act
        var response = await client.PostAsync($"/api/orders/{orderId}/payments", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreatePayment_WithSameIdempotencyKey_ShouldReturnSamePayment()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);
        var idempotencyKey = Guid.NewGuid().ToString();
        client.DefaultRequestHeaders.Add("Idempotency-Key", idempotencyKey);

        // Act - First request
        var response1 = await client.PostAsync($"/api/orders/{orderId}/payments", null);
        var payment1 = await response1.Content.ReadFromJsonAsync<PaymentResponse>();

        // Act - Second request with same idempotency key
        var response2 = await client.PostAsync($"/api/orders/{orderId}/payments", null);
        var payment2 = await response2.Content.ReadFromJsonAsync<PaymentResponse>();

        // Assert
        response1.StatusCode.Should().Be(HttpStatusCode.Created);
        response2.StatusCode.Should().Be(HttpStatusCode.Created);
        payment1!.Id.Should().Be(payment2!.Id); // Same payment returned (idempotent)
    }

    [Fact]
    public async Task CreatePayment_ForNonExistentOrder_ShouldReturnNotFound()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());

        // Act
        var response = await client.PostAsync($"/api/orders/{Guid.NewGuid()}/payments", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ConfirmPayment_WithValidPayment_ShouldReturnOk()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);
        
        // Create payment
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var createResponse = await client.PostAsync($"/api/orders/{orderId}/payments", null);
        var payment = await createResponse.Content.ReadFromJsonAsync<PaymentResponse>();

        // Act - Confirm payment
        client.DefaultRequestHeaders.Remove("Idempotency-Key");
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var response = await client.PostAsync($"/api/payments/{payment!.Id}/confirm", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var confirmedPayment = await response.Content.ReadFromJsonAsync<PaymentResponse>();
        confirmedPayment!.Status.Should().Be("Successful");
        confirmedPayment.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ConfirmPayment_TwiceWithDifferentKeys_ShouldReturnConflict()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);

        // Create payment
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var createResponse = await client.PostAsync($"/api/orders/{orderId}/payments", null);
        var payment = await createResponse.Content.ReadFromJsonAsync<PaymentResponse>();

        // First confirmation - should succeed
        client.DefaultRequestHeaders.Remove("Idempotency-Key");
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var firstConfirm = await client.PostAsync($"/api/payments/{payment!.Id}/confirm", null);
        firstConfirm.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act - Second confirmation with different key - should fail
        client.DefaultRequestHeaders.Remove("Idempotency-Key");
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var response = await client.PostAsync($"/api/payments/{payment.Id}/confirm", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ConfirmPayment_ForAlreadyPaidOrder_ShouldReturnConflict()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);

        // Create and confirm first payment
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var firstPaymentResponse = await client.PostAsync($"/api/orders/{orderId}/payments", null);
        var firstPayment = await firstPaymentResponse.Content.ReadFromJsonAsync<PaymentResponse>();
        
        client.DefaultRequestHeaders.Remove("Idempotency-Key");
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        await client.PostAsync($"/api/payments/{firstPayment!.Id}/confirm", null);

        // Create second payment for same order
        client.DefaultRequestHeaders.Remove("Idempotency-Key");
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var secondPaymentResponse = await client.PostAsync($"/api/orders/{orderId}/payments", null);

        // Assert - Creating payment for already paid order should fail
        secondPaymentResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetPaymentsByOrder_ShouldReturnPayments()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var orderId = await CreateOrderAsync(client);

        // Create payment
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        await client.PostAsync($"/api/orders/{orderId}/payments", null);

        // Act
        var response = await client.GetAsync($"/api/orders/{orderId}/payments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payments = await response.Content.ReadFromJsonAsync<List<PaymentResponse>>();
        payments.Should().NotBeNull();
        payments!.Count.Should().BeGreaterOrEqualTo(1);
        payments.All(p => p.OrderId == orderId).Should().BeTrue();
    }

    [Fact]
    public async Task GetPaymentsByOrder_WithoutAuth_ShouldReturnUnauthorized()
    {
        // Arrange
        var client = _factory.CreateClient(); // No auth header

        // Act
        var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}/payments");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private record PaymentResponse(Guid Id, Guid OrderId, Guid UserId, decimal Amount, string Status,
        string? ExternalTransactionId, string? FailureReason, DateTime CreatedAt, DateTime? ProcessedAt);
    private record OrderResponse(Guid Id, Guid UserId, decimal Amount, string Currency, string Status, DateTime CreatedAt, DateTime? UpdatedAt);
}
