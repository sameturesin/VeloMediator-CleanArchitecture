using VeloMediator;

namespace Shop.Domain;

public enum OrderStatus
{
    AwaitingPayment,
    Paid,
    Cancelled,
}

/// <summary>Knows its rules and nothing about databases, HTTP or other modules.</summary>
public sealed class Order : Entity
{
    private readonly List<OrderLine> _lines = [];

    private Order(string customerId, string address, string paymentToken, DateTimeOffset placedAt)
        => (Id, CustomerId, Address, PaymentToken, PlacedAt) = (Guid.CreateVersion7(), customerId, address, paymentToken, placedAt);

    /// <summary>Created here and not by the database, so that events can carry it before the order is saved.</summary>
    public Guid Id { get; private set; }

    public string CustomerId { get; private set; }

    public string Address { get; private set; }

    /// <summary>The payment provider gave it to the browser. The shop never sees a card number.</summary>
    public string PaymentToken { get; private set; }

    public DateTimeOffset PlacedAt { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    public OrderStatus Status { get; private set; }

    public decimal Total { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    public static Order Place(string customerId, string address, string paymentToken, IReadOnlyCollection<OrderLine> lines, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfZero(lines.Count, nameof(lines));
        var order = new Order(customerId, address, paymentToken, now);
        order._lines.AddRange(lines);
        order.Total = lines.Sum(static l => l.UnitPrice * l.Quantity);
        order.Raise(new OrderPlaced(order.Id, customerId, order.Pieces())); // inside the transaction
        order.Raise(new PaymentDue(order.Id));                              // after the commit
        return order;
    }

    /// <returns>False when the order does not wait for a payment.</returns>
    public bool MarkPaid(DateTimeOffset now)
    {
        if (Status != OrderStatus.AwaitingPayment)
        {
            return false;
        }

        (Status, PaidAt) = (OrderStatus.Paid, now);
        Raise(new OrderPaid(Id, CustomerId, Total));
        return true;
    }

    /// <returns>False when the order is paid or was cancelled before.</returns>
    public bool Cancel(string reason)
    {
        if (Status != OrderStatus.AwaitingPayment)
        {
            return false;
        }

        Status = OrderStatus.Cancelled;
        Raise(new OrderCancelled(Id, CustomerId, reason, Pieces()));
        return true;
    }

    private OrderedPieces[] Pieces() => [.. _lines.Select(static l => new OrderedPieces(l.ProductId, l.Quantity))];
}

/// <summary>Keeps the name and the price of the day of the order.</summary>
public sealed class OrderLine(Guid productId, string productName, int quantity, decimal unitPrice)
{
    public Guid ProductId { get; private set; } = productId;

    public string ProductName { get; private set; } = productName;

    public int Quantity { get; private set; } = quantity;

    public decimal UnitPrice { get; private set; } = unitPrice;
}

public sealed record OrderedPieces(Guid ProductId, int Quantity);

/// <summary>Something that happened to an order. Its history contains all of them.</summary>
public interface IOrderEvent : IDomainEvent
{
    Guid OrderId { get; }
}

// An IDomainEvent is handled inside the transaction. If a handler fails, the whole command is taken back.
public sealed record OrderPlaced(Guid OrderId, string CustomerId, IReadOnlyList<OrderedPieces> Pieces) : IOrderEvent;

public sealed record OrderPaid(Guid OrderId, string CustomerId, decimal Total) : IOrderEvent;

public sealed record OrderCancelled(Guid OrderId, string CustomerId, string Reason, IReadOnlyList<OrderedPieces> Pieces) : IOrderEvent;

/// <summary>An <see cref="IOutboxMessage"/> is stored in the same commit and handled afterwards, at least once.</summary>
[MessageName("shop.payment-due.v1")]
public sealed record PaymentDue(Guid OrderId) : IOutboxMessage;
