using System.Text.Json.Serialization;

namespace OrderPaymentService.Payments.Application.DTOs;

public record PaymentDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }
    
    [JsonPropertyName("orderId")]
    public Guid OrderId { get; init; }
    
    [JsonPropertyName("userId")]
    public Guid UserId { get; init; }
    
    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }
    
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
    
    [JsonPropertyName("externalTransactionId")]
    public string? ExternalTransactionId { get; init; }
    
    [JsonPropertyName("failureReason")]
    public string? FailureReason { get; init; }
    
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; init; }
    
    [JsonPropertyName("processedAt")]
    public DateTime? ProcessedAt { get; init; }

    [JsonConstructor]
    public PaymentDto(
        Guid id, 
        Guid orderId, 
        Guid userId, 
        decimal amount, 
        string status, 
        string? externalTransactionId, 
        string? failureReason, 
        DateTime createdAt, 
        DateTime? processedAt)
    {
        Id = id;
        OrderId = orderId;
        UserId = userId;
        Amount = amount;
        Status = status;
        ExternalTransactionId = externalTransactionId;
        FailureReason = failureReason;
        CreatedAt = createdAt;
        ProcessedAt = processedAt;
    }
}
