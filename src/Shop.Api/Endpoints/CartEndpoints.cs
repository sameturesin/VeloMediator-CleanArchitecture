using Shop.Application.Carts;
using Shop.Application.Products;
using VeloMediator;
using VeloMediator.AspNetCore;

namespace Shop.Api.Endpoints;

/// <summary>Endpoints translate between HTTP and messages, and do nothing else.</summary>
internal static class CartEndpoints
{
    public static void MapCart(this IEndpointRouteBuilder app)
    {
        var cart = app.MapGroup("/cart").WithTags("Cart");

        cart.MapGet("", static async (ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetCart(), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        cart.MapPost("", static async (AddToCart command, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(command, cancellationToken)).ToHttpResult(static _ => TypedResults.NoContent()));

        cart.MapDelete("/{productId:guid}", static async (Guid productId, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new RemoveFromCart(productId), cancellationToken)).ToHttpResult(static _ => TypedResults.NoContent()));

        // Neither a command nor a query, and its response cannot hold a failure.
        app.MapGet("/shipping", static (decimal weight, bool express, ISender sender, CancellationToken cancellationToken)
            => sender.Send(new CalculateShipping(weight, express), cancellationToken)).WithTags("Cart");
    }
}
