using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Orders;

/// <summary>
/// Orders what is in the cart. A second request with the same key gets the first answer and orders nothing.
/// </summary>
[RequirePermission(Permissions.Shop)]
[InvalidatesCache(CacheTags.Stock, CacheTags.Orders)]
public sealed partial record PlaceOrder(string IdempotencyKey, string Address, string PaymentToken) : IShopCommand<Guid>, IIdempotent;

internal sealed class PlaceOrderValidator : AbstractValidator<PlaceOrder>
{
    public PlaceOrderValidator()
    {
        RuleFor(static o => o.Address).NotEmpty().MaximumLength(500);
        RuleFor(static o => o.PaymentToken).NotEmpty().MaximumLength(100);
    }
}

internal sealed class PlaceOrderHandler(IShopDb db, IRequestUser user, TimeProvider clock) : IRequestHandler<PlaceOrder, Result<Guid>>
{
    public async ValueTask<Result<Guid>> Handle(PlaceOrder request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        var cart = await db.Carts.SingleOrDefaultAsync(c => c.CustomerId == customer, cancellationToken);
        if (cart is not { Lines.Count: > 0 })
        {
            return new Failure(FailureKind.Conflict, "cart.empty", "The cart is empty.");
        }

        var ids = cart.Lines.Select(static l => l.ProductId).ToArray();
        var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(static p => p.Id, cancellationToken);
        foreach (var line in cart.Lines)
        {
            if (!products[line.ProductId].Take(line.Quantity))
            {
                // A failure takes everything back, also the pieces that were taken before.
                return new Failure(FailureKind.Conflict, "product.sold-out", $"There are not enough pieces of {products[line.ProductId].Name}.");
            }
        }

        var order = Order.Place(
            customer,
            request.Address,
            request.PaymentToken,
            [.. cart.Lines.Select(l => new OrderLine(l.ProductId, products[l.ProductId].Name, l.Quantity, Pricing.For(user.GroupId, products[l.ProductId].Price)))],
            clock.GetUtcNow());
        db.Orders.Add(order);
        return order.Id;
    }
}

/// <summary>Uses the same <c>DbContext</c> and the same transaction as the command. It does not have to save.</summary>
internal sealed class EmptyCart(IShopDb db) : INotificationHandler<OrderPlaced>
{
    public async ValueTask Handle(OrderPlaced notification, CancellationToken cancellationToken)
        => (await db.Carts.SingleAsync(c => c.CustomerId == notification.CustomerId, cancellationToken)).Clear();
}
