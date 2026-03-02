namespace OrderPaymentService.Shared.Kernel;

public record Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);
    public static readonly Error NullValue = new("Error.NullValue", "A null value was provided");
    
    public static Error NotFound(string entityName, object id) =>
        new($"{entityName}.NotFound", $"{entityName} with id '{id}' was not found");
    
    public static Error Validation(string code, string message) =>
        new($"Validation.{code}", message);
    
    public static Error Conflict(string code, string message) =>
        new($"Conflict.{code}", message);
    
    public static Error Unauthorized(string message = "Unauthorized access") =>
        new("Error.Unauthorized", message);
    
    public static Error Forbidden(string message = "Access denied") =>
        new("Error.Forbidden", message);
}

