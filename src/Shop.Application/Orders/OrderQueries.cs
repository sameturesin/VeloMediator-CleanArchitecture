using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Orders;

public sealed record OrderDto(Guid Id, DateTimeOffset PlacedAt, OrderStatus Status, decimal Total);

[RequirePermission(Permissions.Shop)]
public sealed partial record GetOrder(Guid Id) : IShopQuery<OrderDto>;

internal sealed class GetOrderHandler(IShopDb db, IRequestUser user) : IRequestHandler<GetOrder, Result<OrderDto>>
{
    public async ValueTask<Result<OrderDto>> Handle(GetOrder request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.Id == request.Id && o.CustomerId == customer) // the order of somebody else does not exist for this user
            .Select(static o => new OrderDto(o.Id, o.PlacedAt, o.Status, o.Total))
            .SingleOrDefaultAsync(cancellationToken);
        return order is null ? OrderFailures.Unknown : order;
    }
}

/// <summary>Stored for each user separately. The user is part of the key without any work here. An AI model may ask it for the user.</summary>
[AITool("Lists the latest orders of the user, with the time, the status and the total. Use it for questions about their orders.")]
[RequirePermission(Permissions.Shop)]
[Cached(CacheScope.User, ExpirationSeconds = 60, Tags = [CacheTags.Orders])]
public sealed partial record GetMyOrders : IShopQuery<IReadOnlyList<OrderDto>>, ICacheKey
{
    public string CacheKey => "";
}

internal sealed class GetMyOrdersHandler(IShopDb db, IRequestUser user) : IRequestHandler<GetMyOrders, Result<IReadOnlyList<OrderDto>>>
{
    public async ValueTask<Result<IReadOnlyList<OrderDto>>> Handle(GetMyOrders request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        return await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customer)
            .OrderByDescending(static o => o.PlacedAt).Take(50)
            .Select(static o => new OrderDto(o.Id, o.PlacedAt, o.Status, o.Total))
            .ToListAsync(cancellationToken);
    }
}

/// <summary>Asks another company, so it uses the resilience pipeline "carrier", which the infrastructure defines. While the carrier is down, the circuit answers at once.</summary>
[RequirePermission(Permissions.Shop)]
[CircuitBreaker("carrier")]
[Resilience(Pipeline = "carrier")]
public sealed partial record TrackOrder(Guid Id) : IShopQuery<string>;

internal sealed class TrackOrderHandler(IShopDb db, IRequestUser user, ICarrier carrier) : IRequestHandler<TrackOrder, Result<string>>
{
    public async ValueTask<Result<string>> Handle(TrackOrder request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        return await db.Orders.AnyAsync(o => o.Id == request.Id && o.CustomerId == customer && o.Status == OrderStatus.Paid, cancellationToken)
            ? await carrier.Locate(request.Id, cancellationToken)
            : new Failure(FailureKind.NotFound, "order.not-sent", "There is no parcel for this order.");
    }
}

/// <summary>All orders, one by one. The memory stays the same with a hundred orders and with a million.</summary>
[RequirePermission(Permissions.ExportOrders)]
[Resilience(TimeoutSeconds = 120)]
public sealed partial record ExportOrders : IStreamQuery<ExportedOrder>;

public sealed record ExportedOrder(Guid Id, string CustomerId, OrderStatus Status, decimal Total);

internal sealed class ExportOrdersHandler(IShopDb db) : IStreamQueryHandler<ExportOrders, ExportedOrder>
{
    public async IAsyncEnumerable<ExportedOrder> Handle(ExportOrders query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var orders = db.Orders.AsNoTracking().OrderBy(static o => o.Id).Select(static o => new ExportedOrder(o.Id, o.CustomerId, o.Status, o.Total));
        await foreach (var order in orders.AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            yield return order;
        }
    }
}

internal static class OrderFailures
{
    public static Failure Unknown => new(FailureKind.NotFound, "order.unknown", "There is no such order.");
}
