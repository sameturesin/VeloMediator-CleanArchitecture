namespace Shop.SharedKernel;

/// <summary>What <c>[RequirePermission]</c> may ask for. Constants, because attributes need them.</summary>
public static class Permissions
{
    public const string Shop = "shop";
    public const string ManageProducts = "products.manage";
    public const string ExportOrders = "orders.export";
    public const string ReadReports = "reports.read";
    public const string Operate = "operations";
}
