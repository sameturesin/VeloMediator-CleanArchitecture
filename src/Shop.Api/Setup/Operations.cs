using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Shop.Infrastructure.Persistence;
using Shop.Mailing;
using VeloMediator.Behaviors;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Api.Setup;

/// <summary>A change of the configuration works at once, without a restart. A feature that is not in the configuration is off.</summary>
internal sealed class FeaturesFromConfiguration(IConfiguration configuration) : IFeatureSwitches
{
    public ValueTask<bool> IsOn(string feature, CancellationToken cancellationToken) => new(configuration.GetValue<bool>($"Features:{feature}"));
}

/// <summary>
/// A message that was given up waits for a person, so somebody must hear about it. So must they when messages wait for a long time,
/// because then no worker is running. The metrics <c>velomediator.outbox.*</c> show the same numbers.
/// </summary>
internal sealed class OutboxHealthCheck(ShopDbContext shop, MailingDbContext mailing) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        foreach (var db in (DbContext[])[shop, mailing])
        {
            var status = await db.GetOutboxStatusAsync(cancellationToken);
            if (status.GivenUp > 0 || status.OldestWaiting > TimeSpan.FromMinutes(15))
            {
                return HealthCheckResult.Degraded($"{status.GivenUp} messages could not be delivered, the oldest of the others has been waiting for {status.OldestWaiting}.");
            }
        }

        return HealthCheckResult.Healthy();
    }
}

internal static class OperationServices
{
    public static void AddShopHealthChecks(this IServiceCollection services)
        => services.AddHealthChecks().AddDbContextCheck<ShopDbContext>().AddCheck<OutboxHealthCheck>("outbox");

    /// <summary>
    /// One trace shows the web request, the command, the outbox handler that charged the payment later, and the mail after it. The address of the
    /// receiver is in the standard variable <c>OTEL_EXPORTER_OTLP_ENDPOINT</c>. Without it nothing is sent.
    /// </summary>
    public static void AddShopTelemetry(this IHostApplicationBuilder builder)
    {
        var telemetry = builder.Services.AddOpenTelemetry()
            .WithTracing(static t => t.AddAspNetCoreInstrumentation().AddSource("VeloMediator"))
            .WithMetrics(static m => m.AddAspNetCoreInstrumentation().AddMeter("VeloMediator"));
        if (!string.IsNullOrEmpty(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            telemetry.UseOtlpExporter();
        }
    }

    /// <summary>Lets you choose a demo user on the documentation page.</summary>
    public static void AddShopOpenApi(this IServiceCollection services) => services.AddOpenApi(static o => o.AddDocumentTransformer(static (document, _, _) =>
    {
        document.Info = new OpenApiInfo { Title = "VeloMediator Clean Architecture sample", Version = "v1" };
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Demo user"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = DemoSignIn.Header,
            Description = "ada, grace (wholesale) or admin",
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Demo user", document)] = [] }];
        return Task.CompletedTask;
    }));
}
