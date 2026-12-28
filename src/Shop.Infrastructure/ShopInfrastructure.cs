using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Retry;
using Shop.Application;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Simulation;
using VeloMediator.Behaviors;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Infrastructure;

public static class ShopInfrastructure
{
    public static IServiceCollection AddShopInfrastructure(this IServiceCollection services, string connectionString, IConfiguration outbox)
    {
        services.AddDbContext<ShopDbContext>(o => o.UseNpgsql(connectionString, static npgsql => npgsql
            .EnableRetryOnFailure()
            .MigrationsHistoryTable("__EFMigrationsHistory", ShopDbContext.Schema)));
        services.AddDbContextFactory<AuditDbContext>(o => o.UseNpgsql(connectionString, static npgsql => npgsql
            .EnableRetryOnFailure()
            .MigrationsHistoryTable("__EFMigrationsHistory", AuditDbContext.Schema)));

        // The commands and the outbox handlers of the application project use this context. The mailing module has another one.
        services.AddMediatorDatabase<ShopDbContext>(o =>
        {
            o.ForProjectOf<ShopModule>();
            o.MaxAttempts = outbox.GetValue("MaxAttempts", o.MaxAttempts);
            o.RetryDelay = outbox.GetValue("RetryDelay", o.RetryDelay);
        });

        // EF Core repeats a query after a lost connection (EnableRetryOnFailure). Two layers of retries would multiply.
        services.Configure<RequestResilienceOptions>(static o => o.QueryRetries = 0);
        services.AddResiliencePipeline("carrier", static pipeline => pipeline
            .AddTimeout(TimeSpan.FromSeconds(10))
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder().Handle<HttpRequestException>(),
                MaxRetryAttempts = 2,
                Delay = TimeSpan.FromMilliseconds(200),
                UseJitter = true,
            })
            .AddCircuitBreaker(new() { ShouldHandle = new PredicateBuilder().Handle<HttpRequestException>() }));

        return services
            .AddScoped<IShopDb>(static p => p.GetRequiredService<ShopDbContext>())
            .AddScoped<Outbox>()
            .AddScoped<IOutbox>(static p => p.GetRequiredService<Outbox>())
            .AddScoped<IOutboxAdministration>(static p => p.GetRequiredService<Outbox>())
            .AddSingleton<IAuditWriter, AuditTable>()
            .AddSingleton<IPaymentGateway, SimulatedPaymentGateway>()
            .AddSingleton<ICarrier, SimulatedCarrier>()
            .AddSingleton<ITeamChat, ChatInLog>()
            .AddSingleton(TimeProvider.System);
    }
}
