using VeloMediator;

namespace Shop.Application.Products;

/// <summary>
/// Only calculates, so it is neither a command nor a query but a plain <see cref="IRequest{TResponse}"/>. The handler has no
/// state, so one instance is enough for the whole application.
/// </summary>
public readonly record struct CalculateShipping(decimal WeightInKilograms, bool Express) : IRequest<ShippingCost>;

public readonly record struct ShippingCost(decimal Amount);

[HandlerLifetime(Lifetime.Singleton)]
internal sealed class CalculateShippingHandler : IRequestHandler<CalculateShipping, ShippingCost>
{
    public ValueTask<ShippingCost> Handle(CalculateShipping request, CancellationToken cancellationToken)
        => request.WeightInKilograms <= 0
            // The response type cannot hold a failure. The API still answers with a ProblemDetails response, because of the exception type.
            ? throw new RequestFailedException(new Failure(FailureKind.Validation, "shipping.weight", "The weight must be positive."))
            : new(new ShippingCost((request.Express ? 12m : 5m) + (Math.Ceiling(request.WeightInKilograms) * 1.5m)));
}
