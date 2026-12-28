using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Products;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Carts;

[RequirePermission(Permissions.Shop)]
public sealed partial record AddToCart(Guid ProductId, int Quantity) : IShopCommand<Unit>;

internal sealed class AddToCartValidator : AbstractValidator<AddToCart>
{
    public AddToCartValidator() => RuleFor(static c => c.Quantity).InclusiveBetween(1, 100).WithMessage("Choose between 1 and 100 pieces.");
}

internal sealed class AddToCartHandler(IShopDb db, IRequestUser user) : IRequestHandler<AddToCart, Result<Unit>>
{
    public async ValueTask<Result<Unit>> Handle(AddToCart request, CancellationToken cancellationToken)
    {
        if (!await db.Products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
        {
            return ProductFailures.Unknown;
        }

        var customer = user.RequiredId();
        var cart = await db.Carts.SingleOrDefaultAsync(c => c.CustomerId == customer, cancellationToken);
        if (cart is null)
        {
            cart = new Cart(customer);
            db.Carts.Add(cart);
        }

        cart.Add(request.ProductId, request.Quantity);
        return Unit.Value;
    }
}

[RequirePermission(Permissions.Shop)]
public sealed partial record RemoveFromCart(Guid ProductId) : IShopCommand<Unit>;

internal sealed class RemoveFromCartHandler(IShopDb db, IRequestUser user) : IRequestHandler<RemoveFromCart, Result<Unit>>
{
    public async ValueTask<Result<Unit>> Handle(RemoveFromCart request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        var cart = await db.Carts.SingleOrDefaultAsync(c => c.CustomerId == customer, cancellationToken);
        return cart?.Remove(request.ProductId) == true
            ? Unit.Value
            : new Failure(FailureKind.NotFound, "cart.product-missing", "This product is not in the cart.");
    }
}

public sealed record CartDto(IReadOnlyList<CartItem> Items, decimal Total);

public sealed record CartItem(Guid ProductId, string Name, int Quantity, decimal UnitPrice);

[RequirePermission(Permissions.Shop)]
public sealed partial record GetCart : IShopQuery<CartDto>;

internal sealed class GetCartHandler(IShopDb db, IRequestUser user) : IRequestHandler<GetCart, Result<CartDto>>
{
    public async ValueTask<Result<CartDto>> Handle(GetCart request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        var cart = await db.Carts.AsNoTracking().SingleOrDefaultAsync(c => c.CustomerId == customer, cancellationToken) ?? new Cart(customer);
        var ids = cart.Lines.Select(static l => l.ProductId).ToArray();
        var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(static p => p.Id, cancellationToken);
        CartItem[] items = [.. cart.Lines.Select(l => new CartItem(l.ProductId, products[l.ProductId].Name, l.Quantity, Pricing.For(user.GroupId, products[l.ProductId].Price)))];
        return new CartDto(items, items.Sum(static i => i.UnitPrice * i.Quantity));
    }
}
