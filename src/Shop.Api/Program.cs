using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using Shop.Api.Endpoints;
using Shop.Api.Setup;
using Shop.Application;
using Shop.Infrastructure;
using Shop.Mailing;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.AspNetCore;
using VeloMediator.Behaviors;
using VeloMediator.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var database = builder.Configuration.GetDatabase();

builder.Services.AddShopInfrastructure(database, builder.Configuration.GetSection("Outbox"));
builder.Services.AddShopValidators();
builder.Services.AddMailing(database);
builder.Services.AddHybridCache();

// The first behavior is the outermost one. The compiler checks the order where a mistake is dangerous, for example a cache that would
// answer before the permission is checked.
builder.Services.AddMediator(static m => m
    .AddModule<ShopModule>()
    .AddModule<MailingModule>()
    .AddBehavior(typeof(LoggingBehavior<,>))             // name, time and outcome of every request
    .AddBehavior(typeof(AuditBehavior<,>))               // commands: who did what
    .AddBehavior(typeof(ValidationBehavior<,>))          // FluentValidation
    .AddBehavior(typeof(AuthorizationBehavior<,>))       // [RequirePermission]
    .AddBehavior(typeof(FeatureBehavior<,>))             // [RequireFeature]
    .AddBehavior(typeof(ThrottleBehavior<,>))            // only requests with IThrottled
    .AddBehavior(typeof(CachingBehavior<,>))             // [Cached] and [InvalidatesCache]
    .AddBehavior(typeof(KnownErrorsBehavior<,>), ServiceLifetime.Singleton) // exceptions with a meaning become failures
    .AddBehavior(typeof(CircuitBreakerBehavior<,>))      // [CircuitBreaker]: does not ask a service that keeps failing
    .AddBehavior(typeof(ResilienceBehavior<,>))          // time limits, and [Resilience]
    .AddBehavior(typeof(TransactionBehavior<,>))         // commands: save and commit, or take everything back
    .AddBehavior(typeof(IdempotencyBehavior<,>))         // IIdempotent: the second click gets the first answer
    .AddBehavior(typeof(StreamLoggingBehavior<,>))       // stream queries have behaviors of their own
    .AddBehavior(typeof(StreamAuthorizationBehavior<,>))
    .AddBehavior(typeof(StreamTimeoutBehavior<,>))       // limits the wait for each item, not the whole export
    .AddBehavior(typeof(NotificationLogBehavior<>))      // and so have notifications
    .ConfigureBackground(static o =>
    {
        o.Capacity = 5000; // then Publish waits until there is room
        o.ShutdownTimeout = TimeSpan.FromSeconds(10);
    }));

builder.Services.AddMediatorProblemDetails();
builder.Services.AddControllers().AddJsonOptions(static o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(static o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDemoSignIn(builder.Environment);
builder.Services.AddSingleton<IFeatureSwitches, FeaturesFromConfiguration>();
builder.Services.AddSingleton<Throttle>();
builder.Services.AddScheduledJobs(builder.Configuration);
builder.Services.AddAssistant();
builder.AddShopTelemetry();
builder.Services.AddShopHealthChecks();
builder.Services.AddShopOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.MapControllers();
app.MapCart();
app.MapOrders();
app.MapReports();
app.MapOperations();
app.MapAssistant();
app.MapMailing();
app.MapHealthChecks("/health");
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs");
    await app.PrepareDemoDatabase();
}

await app.AnnounceStart();
await app.RunAsync();
