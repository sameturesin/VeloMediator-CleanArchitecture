using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;

namespace Shop.Application.Products;

[RequirePermission(Permissions.ManageProducts)]
[InvalidatesCache(CacheTags.Products)]
public sealed partial record CreateProduct(string Name, decimal Price, int Stock) : IShopCommand<Guid>;

internal sealed class CreateProductValidator : AbstractValidator<CreateProduct>
{
    /// <summary>A validator may ask the database. Validators of one request run one after the other for that reason.</summary>
    public CreateProductValidator(IShopDb db)
    {
        RuleFor(static p => p.Name).NotEmpty().MaximumLength(Product.MaxNameLength)
            .MustAsync(async (name, token) => !await db.Products.AnyAsync(p => p.Name == name, token)).WithMessage("There is a product with this name.");
        RuleFor(static p => p.Price).GreaterThan(0);
        RuleFor(static p => p.Stock).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CreateProductHandler(IShopDb db) : IRequestHandler<CreateProduct, Result<Guid>>
{
    // The transaction behavior saves and commits after the handler.
    public ValueTask<Result<Guid>> Handle(CreateProduct request, CancellationToken cancellationToken)
    {
        var product = new Product(request.Name, request.Price, request.Stock);
        db.Products.Add(product);
        return new(product.Id);
    }
}

/// <summary>
/// Makes the lists invalid, and of the single products only this one. Setting the same price twice changes nothing, so the command may be
/// repeated when an order changed the product at the same moment.
/// </summary>
[RequirePermission(Permissions.ManageProducts)]
[Resilience(Retries = 3)]
[InvalidatesCache(CacheTags.Products)]
public sealed partial record ChangePrice(Guid ProductId, decimal Price) : IShopCommand<Unit>, ICacheTags
{
    IEnumerable<string> ICacheTags.CacheTags => [CacheTags.Product(ProductId)];
}

internal sealed class ChangePriceValidator : AbstractValidator<ChangePrice>
{
    public ChangePriceValidator() => RuleFor(static p => p.Price).GreaterThan(0);
}

internal sealed class ChangePriceHandler(IShopDb db) : IRequestHandler<ChangePrice, Result<Unit>>
{
    public async ValueTask<Result<Unit>> Handle(ChangePrice request, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken);
        if (product is null)
        {
            return ProductFailures.Unknown;
        }

        product.ChangePrice(request.Price);
        return Unit.Value;
    }
}
