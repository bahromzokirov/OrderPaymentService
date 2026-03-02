using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace OrderPaymentService.IntegrationTests.Endpoints;

public class AuthEndpointsTests(IntegrationTestWebAppFactory factory) : IClassFixture<IntegrationTestWebAppFactory>
{
    [Fact]
    public async Task Register_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new
        {
            Email = $"test-{Guid.NewGuid()}@example.com",
            Password = "Password123!"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        var responseBody = await response.Content.ReadAsStringAsync();
   
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created,
            $"Response: {responseBody}");
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ShouldReturnConflict()
    {
        // Arrange
        var client = factory.CreateClient();
        var email = $"test-{Guid.NewGuid()}@example.com";
        var request = new { Email = email, Password = "Password123!" };

        await client.PostAsJsonAsync("/api/auth/register", request);

        // Act - Try to register same email again
        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        // Assert
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Conflict, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithInvalidEmail_ShouldReturnBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new
        {
            Email = "invalid-email",
            Password = "Password123!"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            $"Response: {await response.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Register_WithWeakPassword_ShouldReturnBadRequest()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new
        {
            Email = $"test-{Guid.NewGuid()}@example.com",
            Password = "123" // Too weak
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        // Arrange
        var client = factory.CreateClient();
        var email = $"test-{Guid.NewGuid()}@example.com";
        var password = "Password123!";

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new { Email = email, Password = password });
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created,
            $"Register failed: {await registerResponse.Content.ReadAsStringAsync()}");

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK,
            $"Login failed: {await response.Content.ReadAsStringAsync()}");

        var content = await response.Content.ReadFromJsonAsync<LoginResponse>();
        content.Should().NotBeNull();
        content!.AccessToken.Should().NotBeNullOrEmpty();
        content.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new
        {
            Email = "nonexistent@example.com",
            Password = "WrongPassword123!"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            $"Response: {await response.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturnUnauthorized()
    {
        // Arrange
        var client = factory.CreateClient();
        var email = $"test-{Guid.NewGuid()}@example.com";
        var correctPassword = "Password123!";
        var wrongPassword = "WrongPassword123!";

        await client.PostAsJsonAsync("/api/auth/register", new { Email = email, Password = correctPassword });

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = wrongPassword });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }


    private record LoginResponse(string AccessToken, DateTime ExpiresAt);
}