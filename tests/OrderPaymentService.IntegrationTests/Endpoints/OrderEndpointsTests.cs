using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace OrderPaymentService.IntegrationTests.Endpoints;

public class OrderEndpointsTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;

    public OrderEndpointsTests(IntegrationTestWebAppFactory factory)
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

    [Fact]
    public async Task CreateOrder_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var request = new { Amount = 100.50m, Currency = "USD" };

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var content = await response.Content.ReadFromJsonAsync<OrderResponse>();
        content.Should().NotBeNull();
        content!.Amount.Should().Be(100.50m);
        content.Currency.Should().Be("USD");
        content.Status.Should().Be("Created");
    }

    [Fact]
    public async Task CreateOrder_WithIdempotencyKey_ShouldBeIdempotent()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var idempotencyKey = Guid.NewGuid().ToString();
        client.DefaultRequestHeaders.Add("Idempotency-Key", idempotencyKey);
        
        var request = new { Amount = 200.50m, Currency = "EUR" };

        // Act - First request
        var response1 = await client.PostAsJsonAsync("/api/orders", request);
        var response1Body = await response1.Content.ReadAsStringAsync();
        
        response1.StatusCode.Should().Be(HttpStatusCode.Created,
            $"First request failed. Status: {response1.StatusCode}, Body: {response1Body}");
        
        var order1 = System.Text.Json.JsonSerializer.Deserialize<OrderResponse>(response1Body,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        // Act - Second request with same idempotency key
        var response2 = await client.PostAsJsonAsync("/api/orders", request);
        var response2Body = await response2.Content.ReadAsStringAsync();
        
        response2.StatusCode.Should().Be(HttpStatusCode.Created,
            $"Second request failed. Status: {response2.StatusCode}, Body: {response2Body}");
        
        var order2 = System.Text.Json.JsonSerializer.Deserialize<OrderResponse>(response2Body,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        // Assert
        order1.Should().NotBeNull();
        order2.Should().NotBeNull();
        order1!.Id.Should().Be(order2!.Id); // Same order returned (idempotent)
    }

    [Fact]
    public async Task CreateOrder_WithInvalidAmount_ShouldReturnBadRequest()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var request = new { Amount = 0m, Currency = "USD" };

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateOrder_WithInvalidCurrency_ShouldReturnBadRequest()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        var request = new { Amount = 100m, Currency = "INVALID" };

        // Act
        var response = await client.PostAsJsonAsync("/api/orders", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetOrder_WithValidId_ShouldReturnOrder()
    {
        // Arrange
        var client = CreateAuthenticatedClient();
        
        // Create order first
        var createResponse = await client.PostAsJsonAsync("/api/orders", new { Amount = 50m, Currency = "GBP" });
        var createdOrder = await createResponse.Content.ReadFromJsonAsync<OrderResponse>();

        // Act
        var response = await client.GetAsync($"/api/orders/{createdOrder!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<OrderResponse>();
        content.Should().NotBeNull();
        content!.Id.Should().Be(createdOrder.Id);
        content.Amount.Should().Be(50m);
    }

    [Fact]
    public async Task GetOrder_WithInvalidId_ShouldReturnNotFound()
    {
        // Arrange
        var client = CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetOrder_WithoutAuth_ShouldReturnUnauthorized()
    {
        // Arrange
        var client = _factory.CreateClient(); // No auth header

        // Act
        var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private record OrderResponse(Guid Id, Guid UserId, decimal Amount, string Currency, string Status, DateTime CreatedAt, DateTime? UpdatedAt);
}
