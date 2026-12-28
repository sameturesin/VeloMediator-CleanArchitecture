using Microsoft.EntityFrameworkCore;
using Polly.CircuitBreaker;
using VeloMediator;

namespace Shop.Infrastructure;

/// <summary>
/// Turns exceptions that have a meaning for the caller into a failure. <c>next.Fail</c> creates the right response for every request
/// without knowing its type.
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
        catch (Exception e) when (e is HttpRequestException or BrokenCircuitException)
        {
            return next.Fail(new Failure(FailureKind.Unavailable, "partner.unavailable", "Another service does not answer. Please try again later."));
        }
    }
}
