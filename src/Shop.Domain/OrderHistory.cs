namespace Shop.Domain;

/// <summary>One line of the history of an order.</summary>
public sealed class OrderHistoryEntry(Guid orderId, string what, DateTimeOffset at)
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public Guid OrderId { get; private set; } = orderId;

    public string What { get; private set; } = what;

    public DateTimeOffset At { get; private set; } = at;
}
