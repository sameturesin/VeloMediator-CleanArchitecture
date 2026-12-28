using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Shop.Application;

namespace Shop.Infrastructure.Simulation;

// These classes stand for services of other companies, so that the sample runs without any account.

/// <summary>
/// The token decides what happens. <c>tok_ok</c>: approved. <c>tok_declined</c>: declined. <c>tok_unstable</c>: the first attempt
/// fails, the second works. <c>tok_down</c>: always fails.
/// </summary>
internal sealed class SimulatedPaymentGateway : IPaymentGateway
{
    private readonly ConcurrentDictionary<Guid, int> _attempts = new();

    public ValueTask<PaymentResult> Charge(Guid orderId, string paymentToken, decimal amount, CancellationToken cancellationToken)
    {
        var attempt = _attempts.AddOrUpdate(orderId, 1, static (_, count) => count + 1);
        return paymentToken switch
        {
            "tok_down" => throw new HttpRequestException("The payment provider does not answer."),
            "tok_unstable" when attempt == 1 => throw new HttpRequestException("The payment provider does not answer."),
            "tok_declined" => new(PaymentResult.Declined),
            _ => new(PaymentResult.Approved),
        };
    }

    public ValueTask Refund(Guid orderId, CancellationToken cancellationToken) => default;
}

/// <summary>Fails when it is asked about an order for the first time. The resilience pipeline asks again.</summary>
internal sealed class SimulatedCarrier : ICarrier
{
    private readonly ConcurrentDictionary<Guid, bool> _asked = new();

    public ValueTask<string> Locate(Guid orderId, CancellationToken cancellationToken)
        => _asked.TryAdd(orderId, true) ? throw new HttpRequestException("The carrier does not answer.") : new("On its way");
}

internal sealed partial class ChatInLog(ILogger<ChatInLog> logger) : ITeamChat
{
    public ValueTask Post(string text, CancellationToken cancellationToken)
    {
        LogPost(text);
        return default;
    }

    [LoggerMessage(1, LogLevel.Information, "Team chat: {Text}")]
    private partial void LogPost(string text);
}
