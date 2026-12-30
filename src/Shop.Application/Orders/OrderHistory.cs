using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Orders;

/// <summary>
/// One class for every event of an order. The build registers it for each type that fulfills the constraint, so a new event is in the
/// history without a change here. It runs in the transaction of the command: there is no change without its line, and no line without the
/// change.
/// </summary>
internal sealed class WriteOrderHistory<T>(IShopDb db, TimeProvider clock) : INotificationHandler<T>
    where T : IOrderEvent
{
    public ValueTask Handle(T notification, CancellationToken cancellationToken)
    {
        db.OrderHistory.Add(new OrderHistoryEntry(notification.OrderId, typeof(T).Name, clock.GetUtcNow()));
        return default;
    }
}

public sealed record OrderHistoryLine(string What, DateTimeOffset At);

[RequirePermission(Permissions.Shop)]
public sealed partial record GetOrderHistory(Guid Id) : IShopQuery<IReadOnlyList<OrderHistoryLine>>;

internal sealed class GetOrderHistoryHandler(IShopDb db, IRequestUser user) : IRequestHandler<GetOrderHistory, Result<IReadOnlyList<OrderHistoryLine>>>
{
    public async ValueTask<Result<IReadOnlyList<OrderHistoryLine>>> Handle(GetOrderHistory request, CancellationToken cancellationToken)
    {
        var customer = user.RequiredId();
        if (!await db.Orders.AnyAsync(o => o.Id == request.Id && o.CustomerId == customer, cancellationToken))
        {
            return OrderFailures.Unknown;
        }

        return await db.OrderHistory.AsNoTracking()
            .Where(e => e.OrderId == request.Id)
            .OrderBy(static e => e.At)
            .Select(static e => new OrderHistoryLine(e.What, e.At))
            .ToListAsync(cancellationToken);
    }
}
