using System.Runtime.CompilerServices;
using VeloMediator;

namespace OldShop;

public sealed record SellCommand(string Product, int Pieces) : ICommand<int>;

public sealed record RestockCommand(string Product, int Pieces) : ICommand<Unit>;

public sealed record StockQuery(string Product) : IQuery<int>;

public sealed record ProductNames : IStreamQuery<string>;

public sealed record Sold(string Product, int Pieces) : INotification;

internal sealed class SellHandler(Stock stock, IPublisher publisher) : IRequestHandler<SellCommand, int>
{
    public async ValueTask<int> Handle(SellCommand request, CancellationToken cancellationToken)
    {
        stock.Pieces[request.Product] -= request.Pieces;
        await publisher.Publish(new Sold(request.Product, request.Pieces), cancellationToken);
        return stock.Pieces[request.Product];
    }
}

internal sealed class RestockHandler(Stock stock) : IRequestHandler<RestockCommand, Unit>
{
    public ValueTask<Unit> Handle(RestockCommand request, CancellationToken cancellationToken)
    {
        stock.Pieces[request.Product] += request.Pieces;
        return ValueTask.FromResult(Unit.Value);
    }
}

internal sealed class StockHandler(Stock stock) : IRequestHandler<StockQuery, int>
{
    public ValueTask<int> Handle(StockQuery request, CancellationToken cancellationToken) => ValueTask.FromResult(stock.Pieces[request.Product]);
}

internal sealed class ProductNamesHandler(Stock stock) : IStreamQueryHandler<ProductNames, string>
{
    public async IAsyncEnumerable<string> Handle(ProductNames request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var name in stock.Pieces.Keys.Order())
        {
            await Task.Yield();
            yield return name;
        }
    }
}

internal sealed class PrintReceipt : INotificationHandler<Sold>
{
    public ValueTask Handle(Sold notification, CancellationToken cancellationToken)
    {
        Console.WriteLine($"Receipt: {notification.Pieces} x {notification.Product}");
        return ValueTask.CompletedTask;
    }
}

internal sealed class TraceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async ValueTask<TResponse> Handle(TRequest request, RequestPipeline<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        Console.WriteLine($"-> {typeof(TRequest).Name}");
        return await next.Invoke(request, cancellationToken);
    }
}

internal sealed class Stock
{
    public Dictionary<string, int> Pieces { get; } = new() { ["Keyboard"] = 10, ["Mouse"] = 3 };
}
