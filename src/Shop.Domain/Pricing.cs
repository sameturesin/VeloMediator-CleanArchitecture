namespace Shop.Domain;

public static class Pricing
{
    public const string Wholesale = "wholesale";

    /// <summary>Wholesale customers pay 10 percent less.</summary>
    public static decimal For(string? customerGroup, decimal price)
        => customerGroup == Wholesale ? decimal.Round(price * 0.9m, 2, MidpointRounding.AwayFromZero) : price;
}
