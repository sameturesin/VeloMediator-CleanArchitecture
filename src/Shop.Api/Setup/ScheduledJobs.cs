using Shop.Application.Orders;
using VeloMediator;

namespace Shop.Api.Setup;

/// <summary>A message that is sent again and again.</summary>
internal sealed record ScheduledJob(TimeSpan Every, object Message);

/// <summary>
/// Knows its messages only as objects, so it uses <c>Send(object)</c>. Each run has a scope of its own and goes through all behaviors,
/// like a message from a web request.
/// </summary>
internal sealed partial class JobRunner(IEnumerable<ScheduledJob> jobs, IServiceScopeFactory scopes, TimeProvider clock, ILogger<JobRunner> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.WhenAll(jobs.Select(job => Repeat(job, stoppingToken)));

    private async Task Repeat(ScheduledJob job, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(job.Every, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await Run(job.Message, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The application stops.
        }
    }

    private async Task Run(object message, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(message, cancellationToken);
        }
#pragma warning disable CA1031 // One failed run must not end the job.
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailed(e, message.GetType().Name);
        }
    }

    [LoggerMessage(1, LogLevel.Error, "The scheduled message {Message} failed")]
    private partial void LogFailed(Exception exception, string message);
}

internal static class JobServices
{
    public static void AddScheduledJobs(this IServiceCollection services, IConfiguration configuration)
    {
        var every = configuration.GetValue("Jobs:CancelUnpaidOrders:Every", TimeSpan.FromMinutes(5));
        var olderThan = configuration.GetValue("Jobs:CancelUnpaidOrders:OlderThan", TimeSpan.FromHours(2));
        services.AddSingleton(new ScheduledJob(every, new CancelUnpaidOrders(olderThan)));
        services.AddHostedService<JobRunner>();
    }
}
