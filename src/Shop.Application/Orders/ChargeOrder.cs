using Microsoft.EntityFrameworkCore;
using Shop.Contracts;
using Shop.Domain;
using VeloMediator;

namespace Shop.Application.Orders;

/// <summary>
/// Runs after the order is committed, in the background and in a transaction of its own. When the payment provider cannot be reached, the
/// exception leaves the message in the outbox, and the handler is repeated later.
/// </summary>
internal sealed class ChargeOrder(IShopDb db, IPaymentGateway gateway, TimeProvider clock) : INotificationHandler<PaymentDue>
{
    public async ValueTask Handle(PaymentDue notification, CancellationToken cancellationToken)
    {
        var order = await db.Orders.SingleAsync(o => o.Id == notification.OrderId, cancellationToken);
        if (order.Status == OrderStatus.Cancelled)
        {
            // An earlier attempt may have charged the order before it was cancelled.
            await gateway.Refund(order.Id, cancellationToken);
            return;
        }

        if (await gateway.Charge(order.Id, order.PaymentToken, order.Total, cancellationToken) == PaymentResult.Approved)
        {
            order.MarkPaid(clock.GetUtcNow());
        }
        else
        {
            order.Cancel("The payment was declined.");
        }
    }
}

/// <summary>Other modules do not know the events of the domain. They get a message with a name that stays the same.</summary>
internal sealed class TellOthersAboutPayment(IOutbox outbox) : INotificationHandler<OrderPaid>
{
    public ValueTask Handle(OrderPaid notification, CancellationToken cancellationToken)
    {
        outbox.Add(new OrderPaidMessage(notification.OrderId, notification.CustomerId, notification.Total));
        return default;
    }
}
