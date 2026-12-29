using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Shop.Infrastructure.Persistence;
using Shop.Mailing;
using Shop.SharedKernel;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Api.Setup;

/// <summary>A change of the configuration works at once, without a restart.</summary>
internal sealed class FeaturesFromConfiguration(IConfiguration configuration) : IFeatureSwitches
{
    public bool IsOn(string feature) => configuration.GetValue($"Features:{feature}", defaultValue: true);
}

/// <summary>
/// A message that was given up waits for a person, so somebody must hear about it. So must they when messages wait for a long time,
/// because then no worker is running.
/// </summary>
internal sealed class OutboxHealthCheck(ShopDbContext shop, MailingDbContext mailing, TimeProvider clock) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var late = clock.GetUtcNow() - TimeSpan.FromMinutes(15);
        var (lost, waiting) = (0, 0);
        foreach (var db in (DbContext[])[shop, mailing])
        {
            lost += await db.Set<OutboxEntry>().CountAsync(static e => e.GivenUpAt != null, cancellationToken);
            waiting += await db.Set<OutboxEntry>().CountAsync(e => e.DeliveredAt == null && e.GivenUpAt == null && e.CreatedAt < late, cancellationToken);
        }

        return lost + waiting == 0
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded($"{lost} messages could not be delivered, {waiting} have been waiting for more than 15 minutes.");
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
