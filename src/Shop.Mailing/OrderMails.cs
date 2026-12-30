using Shop.Contracts;
using VeloMediator;

namespace Shop.Mailing;

/// <summary>
/// The message comes from the outbox of the shop. This handler works in the database of the mailing module, and the inbox there notes in
/// the same commit that the message is finished. So the row is written once, also when the message is delivered twice.
/// </summary>
internal sealed class MailAboutOrders(MailingDbContext db, IMailServer server, TimeProvider clock)
    : INotificationHandler<OrderPaidMessage>, INotificationHandler<OrderCancelledMessage>, INotificationHandler<OrderUnpaidMessage>
{
    public ValueTask Handle(OrderPaidMessage notification, CancellationToken cancellationToken)
        => Send(notification.CustomerId, $"Thank you for order {notification.OrderId}", cancellationToken);

    public ValueTask Handle(OrderCancelledMessage notification, CancellationToken cancellationToken)
        => Send(notification.CustomerId, $"Order {notification.OrderId} was cancelled", cancellationToken);

    public ValueTask Handle(OrderUnpaidMessage notification, CancellationToken cancellationToken)
        => Send(notification.CustomerId, $"Order {notification.OrderId} still waits for your payment", cancellationToken);

    private async ValueTask Send(string customerId, string subject, CancellationToken cancellationToken)
    {
        var mail = new SentMail($"{customerId}@example.com", subject, clock.GetUtcNow());
        await server.Send(mail.Recipient, mail.Subject, cancellationToken);
        db.Mails.Add(mail);
    }
}
