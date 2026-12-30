using VeloMediator;

namespace Shop.Api.Setup;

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
