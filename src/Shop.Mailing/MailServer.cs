using Microsoft.Extensions.Logging;

namespace Shop.Mailing;

public interface IMailServer
{
    ValueTask Send(string recipient, string subject, CancellationToken cancellationToken);
}

/// <summary>Stands for a real mail server. It writes to the log what it would send, which only a sample may do.</summary>
internal sealed partial class MailServerInLog(ILogger<MailServerInLog> logger) : IMailServer
{
    public ValueTask Send(string recipient, string subject, CancellationToken cancellationToken)
    {
        LogMail(recipient, subject);
        return default;
    }

    [LoggerMessage(1, LogLevel.Information, "Mail to {Recipient}: {Subject}")]
    private partial void LogMail(string recipient, string subject);
}
