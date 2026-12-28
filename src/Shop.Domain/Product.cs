namespace Shop.Domain;

public sealed class Product
{
    public const int MaxNameLength = 100;

    public Product(string name, decimal price, int stock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfNegative(stock);
        (Id, Name, Price, Stock) = (Guid.CreateVersion7(), name, price, stock);
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public decimal Price { get; private set; }

    public int Stock { get; private set; }

    public void ChangePrice(decimal price)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        Price = price;
    }

    /// <returns>False when there are not enough pieces. Then nothing has changed.</returns>
    public bool Take(int pieces)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pieces);
        if (pieces > Stock)
        {
            return false;
        }

        Stock -= pieces;
        return true;
    }

    public void PutBack(int pieces)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pieces);
        Stock += pieces;
    }
}
