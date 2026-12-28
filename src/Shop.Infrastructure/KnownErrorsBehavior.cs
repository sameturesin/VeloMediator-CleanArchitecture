using Microsoft.EntityFrameworkCore;
using Polly.CircuitBreaker;
using VeloMediator;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Infrastructure;

/// <summary>
/// Turns exceptions that have a meaning for the caller into a failure. <c>next.Fail</c> creates the right response for every request
/// without knowing its type. It has no state, so it is registered as a singleton.
/// </summary>
public sealed class KnownErrorsBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async ValueTask<TResponse> Handle(TRequest request, RequestPipeline<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next.Invoke(request, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return next.Fail(new Failure(FailureKind.Conflict, "changed-meanwhile", "Somebody else changed the same data. Please try again."));
        }
        catch (CommitOutcomeUnknownException)
        {
            return next.Fail(new Failure(FailureKind.Unavailable, "outcome-unknown", "The connection was lost while saving. Send the request again with the same key."));
        }
        catch (Exception e) when (e is HttpRequestException or BrokenCircuitException)
        {
            return next.Fail(new Failure(FailureKind.Unavailable, "partner.unavailable", "Another service does not answer. Please try again later."));
        }
    }
}
