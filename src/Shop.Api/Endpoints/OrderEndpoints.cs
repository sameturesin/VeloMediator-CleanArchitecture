using Microsoft.AspNetCore.Mvc;
using Shop.Application.Orders;
using VeloMediator;
using VeloMediator.AspNetCore;

namespace Shop.Api.Endpoints;

public sealed record PlaceOrderBody(string Address, string PaymentToken);

internal static class OrderEndpoints
{
    public static void MapOrders(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("", static async (
                PlaceOrderBody body,
                [FromHeader(Name = "Idempotency-Key")] string? key,
                ISender sender,
                CancellationToken cancellationToken)
            => (await sender.Send(new PlaceOrder(key ?? "", body.Address, body.PaymentToken), cancellationToken))
                .ToHttpResult(static r => TypedResults.Created($"/orders/{r.Value}", r.Value)));

        orders.MapGet("", static async (ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetMyOrders(), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        orders.MapGet("/{id:guid}", static async (Guid id, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetOrder(id), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        orders.MapGet("/{id:guid}/history", static async (Guid id, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetOrderHistory(id), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        orders.MapGet("/{id:guid}/parcel", static async (Guid id, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new TrackOrder(id), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        orders.MapDelete("/{id:guid}", static async (Guid id, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new CancelOrder(id), cancellationToken)).ToHttpResult(static _ => TypedResults.NoContent()));

        // ASP.NET Core writes each order while the next one is still on its way from the database.
        orders.MapGet("/export", static (ISender sender, CancellationToken cancellationToken) => sender.Stream(new ExportOrders(), cancellationToken));
    }
}
