using Microsoft.EntityFrameworkCore;
using VeloMediator.Behaviors;

namespace Shop.Infrastructure.Persistence;

public sealed class AuditRow
{
    public long Id { get; private set; }

    public required string Command { get; init; }

    public required string? UserId { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required TimeSpan Duration { get; init; }

    public required AuditOutcome Outcome { get; init; }

    public required string? Reason { get; init; }

    public required string? TraceId { get; init; }
}

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public const string Schema = "audit";

    public DbSet<AuditRow> Entries => Set<AuditRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<AuditRow>().Property(static r => r.Outcome).HasConversion<string>().HasMaxLength(20);
    }
}

/// <summary>
/// Writes with a context of its own. With the one of the command, the entry of a failed command could save the half-finished work of
/// that command.
/// </summary>
internal sealed class AuditTable(IDbContextFactory<AuditDbContext> databases) : IAuditWriter
{
    public async ValueTask Write(AuditEntry entry, CancellationToken cancellationToken)
    {
        await using var db = await databases.CreateDbContextAsync(cancellationToken);
        db.Entries.Add(new AuditRow
        {
            Command = entry.Command,
            UserId = entry.UserId,
            StartedAt = entry.StartedAt,
            Duration = entry.Duration,
            Outcome = entry.Outcome,
            Reason = entry.Reason,
            TraceId = entry.TraceId,
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
