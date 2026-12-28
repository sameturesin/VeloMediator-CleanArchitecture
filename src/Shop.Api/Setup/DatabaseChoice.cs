using Microsoft.EntityFrameworkCore;
using Shop.Database.PostgreSql;
using Shop.Database.SqlServer;

namespace Shop.Api.Setup;

internal static class DatabaseChoice
{
    /// <summary>Your application needs only one of them. The sample has both, to show that nothing else changes.</summary>
    public static Action<DbContextOptionsBuilder, string> GetDatabase(this IConfiguration configuration)
    {
        var product = configuration["Database"] ?? "PostgreSql";
        var connectionString = configuration.GetConnectionString(product) ?? throw new InvalidOperationException($"The connection string '{product}' is missing.");
        return product switch
        {
            "PostgreSql" => PostgreSqlDatabase.Connect(connectionString),
            "SqlServer" => SqlServerDatabase.Connect(connectionString),
            _ => throw new InvalidOperationException("The setting 'Database' must be PostgreSql or SqlServer."),
        };
    }
}
