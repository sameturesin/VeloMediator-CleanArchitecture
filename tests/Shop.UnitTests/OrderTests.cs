using Shop.Domain;

namespace Shop.UnitTests;

/// <summary>The domain needs no mediator, no database and no fakes.</summary>
public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_new_order_raises_one_event_for_the_transaction_and_one_for_the_outbox()
    {
        var order = NewOrder();

        Assert.Equal(95m, order.Total);
        Assert.Equal(OrderStatus.AwaitingPayment, order.Status);
        Assert.Collection(
            order.DomainEvents,
            e => Assert.Equal(order.Id, Assert.IsType<OrderPlaced>(e).OrderId),
            e => Assert.Equal(new PaymentDue(order.Id), e));
    }

    [Fact]
    public void A_paid_order_cannot_be_cancelled()
    {
        var order = NewOrder();

        Assert.True(order.MarkPaid(Now));
        Assert.False(order.Cancel("Too late"));
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.DoesNotContain(order.DomainEvents, e => e is OrderCancelled);
    }

    [Fact]
    public void A_cancelled_order_cannot_be_paid()
    {
        var order = NewOrder();

        Assert.True(order.Cancel("Changed my mind"));
        Assert.False(order.MarkPaid(Now));
        Assert.False(order.Cancel("Again"));
    }

    [Fact]
    public void Taking_too_many_pieces_changes_nothing()
    {
        var product = new Product("Keyboard", 40m, 2);

        Assert.False(product.Take(3));
        Assert.Equal(2, product.Stock);
        Assert.True(product.Take(2));
        Assert.Equal(0, product.Stock);
    }

    private static Order NewOrder() => Order.Place(
        "ada", "Main Street 1", "tok_ok", [new OrderLine(Guid.NewGuid(), "Keyboard", 2, 40m), new OrderLine(Guid.NewGuid(), "Mouse", 1, 15m)], Now);
}
