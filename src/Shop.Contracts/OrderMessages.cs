using VeloMediator;

namespace Shop.Contracts;

/// <summary>
/// What the shop tells other modules. The outbox stores these messages in the commit of the order and delivers them at least once.
/// The name is in the database, so it never changes. The class may be renamed.
/// </summary>
[MessageName("shop.order-paid.v1")]
public sealed record OrderPaidMessage(Guid OrderId, string CustomerId, decimal Total) : IOutboxMessage;

[MessageName("shop.order-cancelled.v1")]
public sealed record OrderCancelledMessage(Guid OrderId, string CustomerId, string Reason) : IOutboxMessage;
