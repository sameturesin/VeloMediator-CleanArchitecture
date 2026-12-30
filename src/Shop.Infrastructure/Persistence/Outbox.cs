using Microsoft.EntityFrameworkCore;
using Shop.Application;
using VeloMediator;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Infrastructure.Persistence;

internal sealed class Outbox(ShopDbContext db) : IOutbox, IOutboxAdministration
{
    public void Add(IOutboxMessage message) => db.AddToOutbox(message);

    public void Add(IOutboxMessage message, DateTimeOffset deliverAt) => db.AddToOutbox(message, deliverAt);

    public async ValueTask<IReadOnlyList<UndeliveredMessage>> List(CancellationToken cancellationToken)
        => await db.Set<OutboxEntry>().AsNoTracking()
            .Where(static e => e.GivenUpAt != null)
            .OrderBy(static e => e.GivenUpAt).Take(100)
            .Select(static e => new UndeliveredMessage(e.Id, e.Name, e.Attempts, e.GivenUpAt!.Value, e.LastError)) // without the content
            .ToListAsync(cancellationToken);

    public async ValueTask<bool> Retry(Guid messageId, CancellationToken cancellationToken) => await db.RetryOutboxMessageAsync(messageId, cancellationToken);

    public async ValueTask<int> RetryAll(CancellationToken cancellationToken) => await db.RetryAllOutboxMessagesAsync(cancellationToken: cancellationToken);
}
