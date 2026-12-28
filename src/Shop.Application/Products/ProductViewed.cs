using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using VeloMediator;

namespace Shop.Application.Products;

/// <summary>
/// Background: nobody waits for the counter. The notification is only in memory, so a crash loses it. That is fine for a counter and
/// wrong for a payment.
/// </summary>
[NotificationStrategy(PublishStrategy.Background)]
public sealed record ProductViewed(Guid ProductId) : INotification;

internal sealed class CountProductView(IShopDb db) : INotificationHandler<ProductViewed>
{
    public async ValueTask Handle(ProductViewed notification, CancellationToken cancellationToken)
    {
        var updated = await db.ProductViews.Where(v => v.ProductId == notification.ProductId)
            .ExecuteUpdateAsync(static s => s.SetProperty(static v => v.Count, static v => v.Count + 1), cancellationToken);
        if (updated == 0)
        {
            db.ProductViews.Add(new ProductViews(notification.ProductId));
            await db.SaveChangesAsync(cancellationToken); // this handler has a scope of its own and no transaction behavior around it
        }
    }
}
