namespace Shop.Domain;

/// <summary>One for each customer.</summary>
public sealed class Cart(string customerId)
{
    private readonly List<CartLine> _lines = [];

    public string CustomerId { get; private set; } = customerId;

    public IReadOnlyList<CartLine> Lines => _lines;

    public void Add(Guid productId, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (_lines.Find(l => l.ProductId == productId) is { } line)
        {
            line.Quantity += quantity;
        }
        else
        {
            _lines.Add(new CartLine(productId, quantity));
        }
    }

    /// <returns>False when the product was not in the cart.</returns>
    public bool Remove(Guid productId) => _lines.RemoveAll(l => l.ProductId == productId) > 0;

    public void Clear() => _lines.Clear();
}

public sealed class CartLine(Guid productId, int quantity)
{
    public Guid ProductId { get; private set; } = productId;

    public int Quantity { get; internal set; } = quantity;
}
