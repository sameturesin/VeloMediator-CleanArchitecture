using Microsoft.EntityFrameworkCore;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Mailing;

public sealed class SentMail(string recipient, string subject, DateTimeOffset sentAt)
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public string Recipient { get; private set; } = recipient;

    public string Subject { get; private set; } = subject;

    public DateTimeOffset SentAt { get; private set; } = sentAt;
}

/// <summary>Public only because the host applies the migrations.</summary>
public sealed class MailingDbContext(DbContextOptions<MailingDbContext> options) : DbContext(options)
{
    public const string Schema = "mailing";

    public DbSet<SentMail> Mails => Set<SentMail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.AddMediatorTables(Schema);
        modelBuilder.Entity<SentMail>(static mail =>
        {
            mail.Property(static m => m.Id).ValueGeneratedNever();
            mail.Property(static m => m.Recipient).HasMaxLength(200);
            mail.Property(static m => m.Subject).HasMaxLength(200);
        });
    }
}
