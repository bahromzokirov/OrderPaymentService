using System.Text.Json.Serialization;

namespace OrderPaymentService.Orders.Application.DTOs;

public record OrderDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }
    
    [JsonPropertyName("userId")]
    public Guid UserId { get; init; }
    
    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }
    
    [JsonPropertyName("currency")]
    public string Currency { get; init; } = string.Empty;
    
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
    
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; init; }
    
    [JsonPropertyName("updatedAt")]
    public DateTime? UpdatedAt { get; init; }

    [JsonConstructor]
    public OrderDto(Guid id, Guid userId, decimal amount, string currency, string status, DateTime createdAt, DateTime? updatedAt)
    {
        Id = id;
        UserId = userId;
        Amount = amount;
        Currency = currency;
        Status = status;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }
}
