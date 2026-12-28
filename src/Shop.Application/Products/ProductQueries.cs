using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Products;

public sealed record ProductDto(Guid Id, string Name, decimal Price, int Stock);

public sealed record ProductPage(int Page, IReadOnlyList<ProductDto> Products);

/// <summary>
/// The same for everyone, so all users share one stored response. A server that did not run the command, and so did not hear that the
/// response became invalid, keeps it in its own memory for at most 10 seconds.
/// </summary>
[Cached(CacheScope.Everyone, ExpirationSeconds = 300, LocalExpirationSeconds = 10, Tags = [CacheTags.Products, CacheTags.Stock])]
public sealed partial record GetProducts(int Page) : IShopQuery<ProductPage>, ICacheKey
{
    public const int PageSize = 20;

    public string CacheKey => $"{Page}";
}

internal sealed class GetProductsHandler(IShopDb db) : IRequestHandler<GetProducts, Result<ProductPage>>
{
    public async ValueTask<Result<ProductPage>> Handle(GetProducts request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var products = await db.Products.AsNoTracking()
            .OrderBy(static p => p.Name).ThenBy(static p => p.Id)
            .Skip((page - 1) * GetProducts.PageSize).Take(GetProducts.PageSize)
            .Select(static p => new ProductDto(p.Id, p.Name, p.Price, p.Stock))
            .ToListAsync(cancellationToken);
        return new ProductPage(page, products);
    }
}

/// <summary>
/// Has a tag that depends on the message, so a new price of one product leaves the others in the cache. An order does not know its
/// products before it runs, so it uses the tag for the stock.
/// </summary>
[Cached(CacheScope.Everyone, ExpirationSeconds = 300, Tags = [CacheTags.Stock])]
public sealed partial record GetProduct(Guid Id) : IShopQuery<ProductDto>, ICacheKey, ICacheTags
{
    public string CacheKey => $"{Id}";

    IEnumerable<string> ICacheTags.CacheTags => [CacheTags.Product(Id)];
}

internal sealed class GetProductHandler(IShopDb db) : IRequestHandler<GetProduct, Result<ProductDto>>
{
    public async ValueTask<Result<ProductDto>> Handle(GetProduct request, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(static p => new ProductDto(p.Id, p.Name, p.Price, p.Stock))
            .SingleOrDefaultAsync(cancellationToken);
        return product is null ? ProductFailures.Unknown : product;
    }
}

/// <summary>
/// Prices of the customer group. Everybody in one group shares the stored response. A customer without a group is never served from the
/// cache.
/// </summary>
[RequirePermission(Permissions.Shop)]
[Cached(CacheScope.Group, ExpirationSeconds = 300, Tags = [CacheTags.Products])]
public sealed partial record GetMyPrices : IShopQuery<IReadOnlyDictionary<string, decimal>>, ICacheKey
{
    public string CacheKey => "";
}

internal sealed class GetMyPricesHandler(IShopDb db, IRequestUser user) : IRequestHandler<GetMyPrices, Result<IReadOnlyDictionary<string, decimal>>>
{
    public async ValueTask<Result<IReadOnlyDictionary<string, decimal>>> Handle(GetMyPrices request, CancellationToken cancellationToken)
    {
        var prices = await db.Products.AsNoTracking().Select(static p => new { p.Name, p.Price }).ToListAsync(cancellationToken);
        return prices.ToDictionary(static p => p.Name, p => Pricing.For(user.GroupId, p.Price));
    }
}

internal static class ProductFailures
{
    public static Failure Unknown => new(FailureKind.NotFound, "product.unknown", "There is no such product.");
}
