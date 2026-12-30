using Microsoft.EntityFrameworkCore;
using Shop.Contracts;
using Shop.Domain;
using VeloMediator;

namespace Shop.Application.Orders;

/// <summary>Stored with the order and delivered half an hour later, also when every server was restarted in between.</summary>
[MessageName("shop.payment-reminder-due.v1")]
public sealed record PaymentReminderDue(Guid OrderId) : IOutboxMessage;

internal sealed class PlanPaymentReminder(IOutbox outbox, TimeProvider clock) : INotificationHandler<OrderPlaced>
{
    public ValueTask Handle(OrderPlaced notification, CancellationToken cancellationToken)
    {
        outbox.Add(new PaymentReminderDue(notification.OrderId), clock.GetUtcNow().AddMinutes(30));
        return default;
    }
}

/// <summary>Most orders are paid by then, and nothing happens.</summary>
internal sealed class RemindAboutPayment(IShopDb db, IOutbox outbox) : INotificationHandler<PaymentReminderDue>
{
    public async ValueTask Handle(PaymentReminderDue notification, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == notification.OrderId, cancellationToken);
        if (order.Status == OrderStatus.AwaitingPayment)
        {
            outbox.Add(new OrderUnpaidMessage(order.Id, order.CustomerId));
        }
    }
}
