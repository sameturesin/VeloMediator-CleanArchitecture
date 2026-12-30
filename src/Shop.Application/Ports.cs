using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using VeloMediator;
using VeloMediator.Behaviors;

namespace Shop.Application;

// What this layer needs from outside. The infrastructure implements it, and tests can replace it.

/// <summary>
/// The application uses EF Core queries directly, which is why it knows <see cref="DbSet{T}"/>. It knows neither the database product
/// nor the mapping.
/// </summary>
public interface IShopDb
{
    DbSet<Product> Products { get; }

    DbSet<Cart> Carts { get; }

    DbSet<Order> Orders { get; }

    DbSet<OrderHistoryEntry> OrderHistory { get; }

    DbSet<ProductViews> ProductViews { get; }

    DbSet<SalesReport> SalesReports { get; }

    /// <summary>Commands do not need it, the transaction behavior saves. Handlers with a scope of their own do.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Stores a message that belongs to no entity. It is written in the commit of the current command.</summary>
public interface IOutbox
{
    void Add(IOutboxMessage message);

    /// <summary>For a message that must not arrive before this time.</summary>
    void Add(IOutboxMessage message, DateTimeOffset deliverAt);
}

public interface IOutboxAdministration
{
    ValueTask<IReadOnlyList<UndeliveredMessage>> List(CancellationToken cancellationToken);

    ValueTask<bool> Retry(Guid messageId, CancellationToken cancellationToken);

    /// <returns>The number of messages.</returns>
    ValueTask<int> RetryAll(CancellationToken cancellationToken);
}

public sealed record UndeliveredMessage(Guid Id, string Name, int Attempts, DateTimeOffset GivenUpAt, string? LastError);

public enum PaymentResult
{
    Approved,
    Declined,
}

/// <summary>Both methods recognize the order, so calling them twice charges or refunds once.</summary>
public interface IPaymentGateway
{
    ValueTask<PaymentResult> Charge(Guid orderId, string paymentToken, decimal amount, CancellationToken cancellationToken);

    /// <summary>Does nothing when the order was never charged.</summary>
    ValueTask Refund(Guid orderId, CancellationToken cancellationToken);
}

public interface ICarrier
{
    ValueTask<string> Locate(Guid orderId, CancellationToken cancellationToken);
}

public interface ITeamChat
{
    ValueTask Post(string text, CancellationToken cancellationToken);
}

internal static class RequestUserExtensions
{
    /// <summary>For requests with a permission: the authorization behavior has already refused everybody who is not signed in.</summary>
    public static string RequiredId(this IRequestUser user) => user.UserId ?? throw new InvalidOperationException("This request needs a signed-in user.");
}
