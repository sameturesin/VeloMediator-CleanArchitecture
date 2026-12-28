using Microsoft.EntityFrameworkCore;
using Shop.Contracts;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Orders;

[RequirePermission(Permissions.Shop)]
[InvalidatesCache(CacheTags.Stock, CacheTags.Orders)]
public sealed partial record CancelOrder(Guid OrderId) : IShopCommand<Unit>;

internal sealed class CancelOrderHandler(IShopDb db, IRequestUser user) : IRequestHandler<CancelOrder, Result<Unit>>
{
    public async ValueTask<Result<Unit>> Handle(CancelOrder request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == request.OrderId && o.CustomerId == customer, cancellationToken);
        return order is null ? OrderFailures.Unknown
            : order.Cancel("Cancelled by the customer.") ? Unit.Value
            : new Failure(FailureKind.Conflict, "order.closed", "The order is paid or was cancelled before.");
    }
}

/// <summary>
/// Sent by a scheduled job and by nobody else: there is no endpoint for it. A job has no user, so there is no permission to check.
/// </summary>
[AllowEveryone]
[InvalidatesCache(CacheTags.Stock, CacheTags.Orders)]
public sealed partial record CancelUnpaidOrders(TimeSpan OlderThan) : IShopCommand<int>;

internal sealed class CancelUnpaidOrdersHandler(IShopDb db, TimeProvider clock) : IRequestHandler<CancelUnpaidOrders, Result<int>>
{
    public async ValueTask<Result<int>> Handle(CancelUnpaidOrders request, CancellationToken cancellationToken)
    {
        var limit = clock.GetUtcNow() - request.OlderThan;
        var orders = await db.Orders.Where(o => o.Status == OrderStatus.AwaitingPayment && o.PlacedAt < limit)
            .OrderBy(static o => o.PlacedAt).Take(100).ToListAsync(cancellationToken);
        return orders.Count(static o => o.Cancel("The payment did not arrive in time."));
    }
}

/// <summary>Three ways lead to a cancelled order. The domain event makes sure that the stock is right after each of them.</summary>
internal sealed class PutPiecesBack(IShopDb db) : INotificationHandler<OrderCancelled>
{
    public async ValueTask Handle(OrderCancelled notification, CancellationToken cancellationToken)
    {
        foreach (var pieces in notification.Pieces)
        {
            (await db.Products.SingleAsync(p => p.Id == pieces.ProductId, cancellationToken)).PutBack(pieces.Quantity);
        }
    }
}

internal sealed class TellOthersAboutCancellation(IOutbox outbox) : INotificationHandler<OrderCancelled>
{
    public ValueTask Handle(OrderCancelled notification, CancellationToken cancellationToken)
    {
        outbox.Add(new OrderCancelledMessage(notification.OrderId, notification.CustomerId, notification.Reason));
        return default;
    }
}
