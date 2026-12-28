using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Orders;
using Shop.Application.Products;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;
using VeloMediator.Testing;

namespace Shop.IntegrationTests;

/// <summary>The whole application with a real database. Without Docker the tests fail; they are never skipped.</summary>
public abstract class ShopServer(string database, DockerContainer container, Func<string> connectionString) : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async ValueTask InitializeAsync() => await container.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await container.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    public HttpClient As(string user)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-User", user);
        return client;
    }

    /// <summary>Each test sells a product of its own.</summary>
    public async Task<Guid> NewProduct(decimal price, int stock, CancellationToken cancellationToken)
    {
        using var admin = As("admin");
        var response = await admin.PostAsJsonAsync("/products", new CreateProduct($"Product {Guid.NewGuid():N}", price, stock), cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(cancellationToken);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseEnvironment("Development")
        .UseSetting("Database", database)
        .UseSetting($"ConnectionStrings:{database}", connectionString())
        .UseSetting("Outbox:MaxAttempts", "3")
        .UseSetting("Outbox:RetryDelay", "00:00:00.100")
        .ConfigureServices(static services => services.RecordMessages()); // the messages still reach their handlers
}

public sealed class PostgreSqlShop : ShopServer
{
    public PostgreSqlShop()
        : this(new PostgreSqlBuilder("postgres:17-alpine").Build())
    {
    }

    private PostgreSqlShop(PostgreSqlContainer container)
        : base("PostgreSql", container, container.GetConnectionString)
    {
    }
}

public sealed class SqlServerShop : ShopServer
{
    public SqlServerShop()
        : this(new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build())
    {
    }

    // The database "shop" does not exist yet. The migrations create it.
    private SqlServerShop(MsSqlContainer container)
        : base("SqlServer", container, () => container.GetConnectionString().Replace("Database=master", "Database=shop", StringComparison.OrdinalIgnoreCase))
    {
    }
}

internal static class ShopClient
{
    public static async Task<T> Read<T>(this HttpClient client, string path, CancellationToken cancellationToken)
        => await client.GetFromJsonAsync<T>(path, ShopServer.Json, cancellationToken) ?? throw new InvalidOperationException($"{path} returned nothing.");

    public static async Task<HttpResponseMessage> Order(this HttpClient client, string paymentToken, string key, CancellationToken cancellationToken, string address = "Main Street 1")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = JsonContent.Create(new { address, paymentToken }) };
        request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request, cancellationToken);
    }

    /// <summary>Puts pieces into the cart and orders them.</summary>
    public static async Task<Guid> Buy(this HttpClient client, Guid product, int quantity, string paymentToken, CancellationToken cancellationToken)
    {
        (await client.PostAsJsonAsync("/cart", new { productId = product, quantity }, cancellationToken)).EnsureSuccessStatusCode();
        var response = await client.Order(paymentToken, Guid.NewGuid().ToString(), cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(cancellationToken);
    }

    public static Task<OrderDto> OrderWhen(this HttpClient client, Guid id, Func<OrderDto, bool> ready, CancellationToken cancellationToken)
        => Until(() => client.Read<OrderDto>($"/orders/{id}", cancellationToken), ready, cancellationToken);

    /// <summary>Work in the background needs a moment. Asks again until it is done, for at most 20 seconds.</summary>
    public static async Task<T> Until<T>(Func<Task<T>> read, Func<T, bool> ready, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(20));
        while (true)
        {
            var value = await read();
            if (ready(value))
            {
                return value;
            }

            await Task.Delay(50, limit.Token);
        }
    }
}
