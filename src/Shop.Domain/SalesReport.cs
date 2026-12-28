namespace Shop.Domain;

/// <summary>The sales of one day, as they were when the report was written.</summary>
public sealed class SalesReport(DateOnly day)
{
    public DateOnly Day { get; private set; } = day;

    public int Orders { get; private set; }

    public decimal Revenue { get; private set; }

    public void Update(int orders, decimal revenue) => (Orders, Revenue) = (orders, revenue);
}

/// <summary>How often a product page was opened. Roughly: a crash loses some.</summary>
public sealed class ProductViews(Guid productId)
{
    public Guid ProductId { get; private set; } = productId;

    public long Count { get; private set; } = 1;
}
