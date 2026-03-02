using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OrderPaymentService.Payments.Application.Commands.ConfirmPayment;
using OrderPaymentService.Payments.Application.Commands.CreatePayment;
using OrderPaymentService.Payments.Application.DTOs;
using OrderPaymentService.Payments.Application.Queries.GetPaymentsByOrder;

namespace OrderPaymentService.Payments.Api;

public static class PaymentsEndpoints
{
    public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api")
            .WithTags("Payments")
            .RequireAuthorization();

        // Create payment for order
        group.MapPost("/orders/{orderId:guid}/payments", CreatePayment)
            .WithName("CreatePayment")
            .WithSummary("Create a payment for an order")
            .Produces<PaymentDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .RequireRateLimiting("payment");

        // Confirm payment
        group.MapPost("/payments/{paymentId:guid}/confirm", ConfirmPayment)
            .WithName("ConfirmPayment")
            .WithSummary("Confirm and process a pending payment")
            .Produces<PaymentDto>()
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .RequireRateLimiting("payment");

        // Get payments for order
        group.MapGet("/orders/{orderId:guid}/payments", GetPaymentsByOrder)
            .WithName("GetPaymentsByOrder")
            .WithSummary("Get all payments for an order")
            .Produces<IReadOnlyList<PaymentDto>>()
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> CreatePayment(
        Guid orderId,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext);
        if (userId is null)
            return Results.Unauthorized();

        var idempotencyKey = httpContext.Request.Headers["Idempotency-Key"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Idempotency-Key"] = ["Idempotency-Key header is required"]
            });
        }

        var command = new CreatePaymentCommand(orderId, userId.Value, idempotencyKey);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                var code when code.Contains("NotFound") => Results.NotFound(new { error = result.Error.Message }),
                var code when code.Contains("Conflict") => Results.Conflict(new { error = result.Error.Message }),
                _ => Results.BadRequest(new { error = result.Error.Message })
            };
        }

        return Results.Created($"/api/payments/{result.Value.Id}", result.Value);
    }

    private static async Task<IResult> ConfirmPayment(
        Guid paymentId,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext);
        if (userId is null)
            return Results.Unauthorized();

        var idempotencyKey = httpContext.Request.Headers["Idempotency-Key"].FirstOrDefault();

        var command = new ConfirmPaymentCommand(paymentId, userId.Value, idempotencyKey);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                var code when code.Contains("NotFound") => Results.NotFound(new { error = result.Error.Message }),
                var code when code.Contains("Conflict") => Results.Conflict(new { error = result.Error.Message }),
                var code when code.Contains("Declined") => Results.UnprocessableEntity(new { error = result.Error.Message }),
                _ => Results.BadRequest(new { error = result.Error.Message })
            };
        }

        return Results.Ok(result.Value);
    }

    private static async Task<IResult> GetPaymentsByOrder(
        Guid orderId,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext);
        if (userId is null)
            return Results.Unauthorized();

        var query = new GetPaymentsByOrderQuery(orderId, userId.Value);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code.Contains("NotFound")
                ? Results.NotFound(new { error = result.Error.Message })
                : Results.BadRequest(new { error = result.Error.Message });
        }

        return Results.Ok(result.Value);
    }

    private static Guid? GetUserId(HttpContext httpContext)
    {
        var userIdClaim = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
