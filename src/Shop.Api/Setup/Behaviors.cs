using System.Reflection;
using System.Runtime.CompilerServices;
using VeloMediator;

namespace Shop.Api.Setup;

/// <summary>
/// The ready-made resilience behavior is for requests. This one gives <c>[Resilience(TimeoutSeconds = ...)]</c> a meaning for stream
/// queries, and says so with <see cref="HonorsAttribute"/>. Without it, the build would warn that the attribute has no effect.
/// </summary>
[Honors(typeof(ResilienceAttribute))]
internal sealed class StreamTimeLimitBehavior<TQuery, T> : IStreamBehavior<TQuery, T>
    where TQuery : IStreamQuery<T>
{
    private static readonly double Seconds = typeof(TQuery).GetCustomAttribute<ResilienceAttribute>()?.TimeoutSeconds ?? 0;

    public async IAsyncEnumerable<T> Handle(TQuery query, StreamPipeline<TQuery, T> next, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (Seconds > 0)
        {
            limit.CancelAfter(TimeSpan.FromSeconds(Seconds));
        }

        await foreach (var item in next.Invoke(query, limit.Token))
        {
            yield return item;
        }
    }
}

/// <summary>Runs around each handler of a notification. It logs the name and never the content.</summary>
internal sealed partial class NotificationLogBehavior<TNotification>(ILogger<NotificationLog> logger) : INotificationBehavior<TNotification>
    where TNotification : INotification
{
    public ValueTask Handle(TNotification notification, NotificationPipeline<TNotification> next, CancellationToken cancellationToken)
    {
        LogHandling(logger, typeof(TNotification).Name);
        return next.Invoke(notification, cancellationToken);
    }

    [LoggerMessage(1, LogLevel.Debug, "Handling {Notification}")]
    private static partial void LogHandling(ILogger logger, string notification);
}

/// <summary>The log category, the same for all notifications.</summary>
internal sealed class NotificationLog;
