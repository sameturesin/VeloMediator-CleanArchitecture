namespace Shop.Application;

/// <summary>Names of cached data. A command that changes the data makes everything with the same tag invalid.</summary>
internal static class CacheTags
{
    public const string Products = "products";
    public const string Orders = "orders";

    /// <summary>Everything that shows how many pieces are left. An order changes that, but not the names and prices.</summary>
    public const string Stock = "stock";

    public static string Product(Guid id) => $"product:{id}";
}
