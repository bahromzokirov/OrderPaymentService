using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OrderPaymentService.Orders.Application.Commands.CreateOrder;
using OrderPaymentService.Orders.Application.DTOs;
using OrderPaymentService.Orders.Application.Queries.GetOrder;

namespace OrderPaymentService.Orders.Api;

public static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders")
            .WithTags("Orders")
            .RequireAuthorization();

        group.MapPost("", CreateOrder)
            .WithName("CreateOrder")
            .WithSummary("Create a new order")
            .Produces<OrderDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .RequireRateLimiting("fixed");

        group.MapGet("{id:guid}", GetOrder)
            .WithName("GetOrder")
            .WithSummary("Get order by ID")
            .Produces<OrderDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> CreateOrder(
        CreateOrderRequest request,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext);
        if (userId is null)
            return Results.Unauthorized();

        var idempotencyKey = httpContext.Request.Headers["Idempotency-Key"].FirstOrDefault();

        var command = new CreateOrderCommand(
            userId.Value,
            request.Amount,
            request.Currency,
            idempotencyKey);

        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
            return Results.BadRequest(new { error = result.Error.Message });

        return Results.Created($"/api/orders/{result.Value.Id}", result.Value);
    }

    private static async Task<IResult> GetOrder(
        Guid id,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext);
        if (userId is null)
            return Results.Unauthorized();

        var query = new GetOrderQuery(id, userId.Value);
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

public record CreateOrderRequest(decimal Amount, string Currency);
