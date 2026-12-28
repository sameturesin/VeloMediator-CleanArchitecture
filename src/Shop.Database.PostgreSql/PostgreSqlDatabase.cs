using Microsoft.EntityFrameworkCore;

namespace Shop.Database.PostgreSql;

/// <summary>The only project that knows PostgreSQL. It also holds the migrations for it.</summary>
public static class PostgreSqlDatabase
{
    /// <returns>What each context of the application calls, with the name of its schema.</returns>
    public static Action<DbContextOptionsBuilder, string> Connect(string connectionString) => (options, schema) => options.UseNpgsql(connectionString, database => database
        .EnableRetryOnFailure() // the transaction behavior runs the whole handler again after a deadlock or a lost connection
        .MigrationsAssembly(typeof(PostgreSqlDatabase).Assembly)
        .MigrationsHistoryTable("__EFMigrationsHistory", schema));
}
