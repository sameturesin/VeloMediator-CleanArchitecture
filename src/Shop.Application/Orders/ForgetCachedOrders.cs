using Microsoft.Extensions.Caching.Hybrid;
using Shop.Contracts;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application.Orders;

/// <summary>
/// The payment is handled in the background and not by a command, so <c>[InvalidatesCache]</c> cannot help here. These messages arrive
/// after the commit, when a new query already sees the new data. The mailing module handles the same messages.
/// </summary>
internal sealed class ForgetCachedOrders(HybridCache cache) : INotificationHandler<OrderPaidMessage>, INotificationHandler<OrderCancelledMessage>
{
    public async ValueTask Handle(OrderPaidMessage notification, CancellationToken cancellationToken)
        => await cache.InvalidateTagsAsync([CacheTags.Orders], cancellationToken);

    public async ValueTask Handle(OrderCancelledMessage notification, CancellationToken cancellationToken)
        => await cache.InvalidateTagsAsync([CacheTags.Orders, CacheTags.Stock], cancellationToken);
}
