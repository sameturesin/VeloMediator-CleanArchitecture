using VeloMediator;

namespace Shop.SharedKernel;

/// <summary>A request that is accepted only once a minute for the same key.</summary>
public interface IThrottled
{
    string ThrottleKey { get; }
}

/// <summary>
/// A behavior with a constraint of its own: it is part of the pipeline only for requests that implement <see cref="IThrottled"/>.
/// All others do not even pay for a check.
/// </summary>
public sealed class ThrottleBehavior<TRequest, TResponse>(Throttle throttle) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>, IThrottled
{
    public ValueTask<TResponse> Handle(TRequest request, RequestPipeline<TRequest, TResponse> next, CancellationToken cancellationToken)
        => throttle.TryEnter($"{typeof(TRequest).Name}|{request.ThrottleKey}")
            ? next.Invoke(request, cancellationToken)
            : new(next.Fail(new Failure(FailureKind.Conflict, "too-soon", "This was done less than a minute ago.")));
}

/// <summary>What the behaviors remember. In the memory of one server, which is enough against a nervous finger.</summary>
public sealed class Throttle(TimeProvider clock)
{
    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(1);

    private readonly Dictionary<string, DateTimeOffset> _until = [];
    private readonly Lock _lock = new();

    public bool TryEnter(string key)
    {
        var now = clock.GetUtcNow();
        lock (_lock)
        {
            foreach (var (old, until) in _until)
            {
                if (until <= now)
                {
                    _until.Remove(old); // a dictionary allows this while it is read
                }
            }

            return _until.TryAdd(key, now + Pause);
        }
    }
}
