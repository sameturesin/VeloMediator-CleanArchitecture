using Microsoft.Extensions.Caching.Hybrid;
using Shop.Contracts;
using VeloMediator;

namespace Shop.Application.Orders;

/// <summary>
/// The payment is handled in the background and not by a command, so <c>[InvalidatesCache]</c> cannot help here. These messages arrive
/// after the commit, when a new query already sees the new data. The mailing module handles the same messages.
/// </summary>
internal sealed class ForgetCachedOrders(HybridCache cache) : INotificationHandler<OrderPaidMessage>, INotificationHandler<OrderCancelledMessage>
{
    public ValueTask Handle(OrderPaidMessage notification, CancellationToken cancellationToken)
        => cache.RemoveByTagAsync(CacheTags.Orders, cancellationToken);

    public ValueTask Handle(OrderCancelledMessage notification, CancellationToken cancellationToken)
        => cache.RemoveByTagAsync([CacheTags.Orders, CacheTags.Stock], cancellationToken);
}
