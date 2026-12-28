using Microsoft.EntityFrameworkCore;
using Shop.Application;
using Shop.Domain;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Infrastructure.Persistence;

public sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options), IShopDb
{
    public const string Schema = "shop";

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<ProductViews> ProductViews => Set<ProductViews>();

    public DbSet<SalesReport> SalesReports => Set<SalesReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.AddMediatorTables(Schema); // outbox, inbox and the answers of idempotent commands

        modelBuilder.Entity<Product>(static product =>
        {
            product.Property(static p => p.Id).ValueGeneratedNever();
            product.Property(static p => p.Name).HasMaxLength(Product.MaxNameLength);
            product.HasIndex(static p => p.Name).IsUnique();
            product.Property(static p => p.Price).HasPrecision(18, 2);
            product.Property<uint>("Version").IsRowVersion(); // two customers cannot both take the last piece
        });

        modelBuilder.Entity<Cart>(static cart =>
        {
            cart.HasKey(static c => c.CustomerId);
            cart.Property(static c => c.CustomerId).HasMaxLength(100);
            cart.OwnsMany(static c => c.Lines, static line =>
            {
                line.ToTable("CartLines").WithOwner().HasForeignKey("CustomerId");
                line.HasKey("CustomerId", nameof(CartLine.ProductId));
                line.HasOne<Product>().WithMany().HasForeignKey(static l => l.ProductId);
            });
        });

        modelBuilder.Entity<Order>(static order =>
        {
            order.Property(static o => o.Id).ValueGeneratedNever();
            order.Property(static o => o.CustomerId).HasMaxLength(100);
            order.Property(static o => o.Address).HasMaxLength(500);
            order.Property(static o => o.PaymentToken).HasMaxLength(100);
            order.Property(static o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(static o => o.Total).HasPrecision(18, 2);
            order.Property<uint>("Version").IsRowVersion(); // a payment and a cancellation at the same time: one of them tries again
            order.HasIndex(static o => new { o.CustomerId, o.PlacedAt });
            order.HasIndex(static o => o.PaidAt);
            order.OwnsMany(static o => o.Lines, static line =>
            {
                line.ToTable("OrderLines").WithOwner().HasForeignKey("OrderId");
                line.HasKey("OrderId", nameof(OrderLine.ProductId));
                line.Property(static l => l.ProductName).HasMaxLength(Product.MaxNameLength);
                line.Property(static l => l.UnitPrice).HasPrecision(18, 2);
            });
        });

        modelBuilder.Entity<ProductViews>(static views => views.HasKey(static v => v.ProductId));
        modelBuilder.Entity<ProductViews>().Property(static v => v.ProductId).ValueGeneratedNever();

        modelBuilder.Entity<SalesReport>(static report =>
        {
            report.HasKey(static r => r.Day);
            report.Property(static r => r.Revenue).HasPrecision(18, 2);
        });
    }
}
