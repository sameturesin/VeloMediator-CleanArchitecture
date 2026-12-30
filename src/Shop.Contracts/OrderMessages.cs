using VeloMediator;

namespace Shop.Contracts;

/// <summary>
/// What the shop tells other modules. The outbox stores these messages in the commit of the order and delivers them at least once.
/// The name is in the database, so it never changes. The class may be renamed.
/// </summary>
/// <remarks>
/// An <see cref="IOrderedMessage"/> is delivered after all earlier ones with the same key. So nobody hears that an order was cancelled
/// before they hear about its payment, and two orders do not wait for each other.
/// </remarks>
[MessageName("shop.order-paid.v1")]
public sealed record OrderPaidMessage(Guid OrderId, string CustomerId, decimal Total) : IOrderedMessage
{
    string IOrderedMessage.OrderingKey => $"{OrderId}";
}

[MessageName("shop.order-cancelled.v1")]
public sealed record OrderCancelledMessage(Guid OrderId, string CustomerId, string Reason) : IOrderedMessage
{
    string IOrderedMessage.OrderingKey => $"{OrderId}";
}

[MessageName("shop.order-unpaid.v1")]
public sealed record OrderUnpaidMessage(Guid OrderId, string CustomerId) : IOrderedMessage
{
    string IOrderedMessage.OrderingKey => $"{OrderId}";
}
