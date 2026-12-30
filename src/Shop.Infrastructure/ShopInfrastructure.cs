using System.Text.Json;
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
    public static IServiceCollection AddShopInfrastructure(this IServiceCollection services, Action<DbContextOptionsBuilder, string> useDatabase, IConfiguration outbox)
    {
        services.AddDbContext<ShopDbContext>(o => useDatabase(o, ShopDbContext.Schema));
        services.AddAuditWriter<ShopDbContext>(); // writes with a context of its own, so refused and failed commands are recorded too

        // The commands and the outbox handlers of the application project use this context. The mailing module has another one.
        services.AddMediatorDatabase<ShopDbContext>(o =>
        {
            o.ForProjectOf<ShopModule>();
            outbox.Bind(o); // times, attempts and parallelism are in appsettings.json
            o.KeepAudit = TimeSpan.FromDays(365);
            o.Json = new JsonSerializerOptions(JsonSerializerDefaults.Web); // how messages and answers are stored
        });

        services.Configure<RequestLoggingOptions>(static o => o.SlowThreshold = TimeSpan.FromMilliseconds(500));
        services.Configure<RequestResilienceOptions>(static o =>
        {
            o.Timeout = TimeSpan.FromSeconds(20);
            o.QueryRetries = 0; // EF Core already repeats after a lost connection. Two layers of retries would multiply.
            o.Delay = TimeSpan.FromMilliseconds(50);

            // For commands with [Resilience(Retries = ...)]. Somebody else was faster: the next attempt starts with the new data. And
            // when the connection was lost during the commit, a command that is safe to repeat finds out what happened.
            var isTransient = o.ShouldRetry;
            o.ShouldRetry = e => e is DbUpdateConcurrencyException or CommitOutcomeUnknownException || isTransient(e);
        });
        services.AddResiliencePipeline("carrier", static pipeline => pipeline
            .AddTimeout(TimeSpan.FromSeconds(10))
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder().Handle<HttpRequestException>(),
                MaxRetryAttempts = 2,
                Delay = TimeSpan.FromMilliseconds(200),
                UseJitter = true,
            }));
        services.Configure<RequestCircuitBreakerOptions>(static o => o.For("carrier", static carrier => carrier.BreakDuration = TimeSpan.FromSeconds(15)));

        return services
            .AddScoped<IShopDb>(static p => p.GetRequiredService<ShopDbContext>())
            .AddScoped<Outbox>()
            .AddScoped<IOutbox>(static p => p.GetRequiredService<Outbox>())
            .AddScoped<IOutboxAdministration>(static p => p.GetRequiredService<Outbox>())
            .AddSingleton<IPaymentGateway, SimulatedPaymentGateway>()
            .AddSingleton<ICarrier, SimulatedCarrier>()
            .AddSingleton<ITeamChat, ChatInLog>()
            .AddSingleton(TimeProvider.System);
    }
}
