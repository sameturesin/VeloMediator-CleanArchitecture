using VeloMediator;

namespace Shop.SharedKernel;

/// <summary>A request that can be switched off while the application runs.</summary>
public interface IFeatureRequest
{
    string Feature { get; }
}

public interface IFeatureSwitches
{
    bool IsOn(string feature);
}

/// <summary>
/// A behavior with a constraint of its own: it is part of the pipeline only for requests that implement <see cref="IFeatureRequest"/>.
/// All others do not even pay for a check.
/// </summary>
public sealed class FeatureBehavior<TRequest, TResponse>(IFeatureSwitches switches) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>, IFeatureRequest
{
    public ValueTask<TResponse> Handle(TRequest request, RequestPipeline<TRequest, TResponse> next, CancellationToken cancellationToken)
        => switches.IsOn(request.Feature)
            ? next.Invoke(request, cancellationToken)
            : new(next.Fail(new Failure(FailureKind.Unavailable, "feature.off", "This feature is switched off at the moment.")));
}
