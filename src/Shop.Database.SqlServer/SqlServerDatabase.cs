using Microsoft.EntityFrameworkCore;

namespace Shop.Database.SqlServer;

/// <summary>The only project that knows SQL Server. It also holds the migrations for it.</summary>
public static class SqlServerDatabase
{
    /// <returns>What each context of the application calls, with the name of its schema.</returns>
    public static Action<DbContextOptionsBuilder, string> Connect(string connectionString) => (options, schema) => options.UseSqlServer(connectionString, database => database
        .EnableRetryOnFailure() // the transaction behavior runs the whole handler again after a deadlock or a lost connection
        .MigrationsAssembly(typeof(SqlServerDatabase).Assembly)
        .MigrationsHistoryTable("__EFMigrationsHistory", schema));
}
