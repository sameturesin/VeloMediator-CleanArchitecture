using System.Runtime.CompilerServices;
using MediatR;

namespace OldShop;

public sealed record SellCommand(string Product, int Pieces) : IRequest<int>;

public sealed record RestockCommand(string Product, int Pieces) : IRequest;

public sealed record StockQuery(string Product) : IRequest<int>;

public sealed record ProductNames : IStreamRequest<string>;

public sealed record Sold(string Product, int Pieces) : INotification;

internal sealed class SellHandler(Stock stock, IPublisher publisher) : IRequestHandler<SellCommand, int>
{
    public async Task<int> Handle(SellCommand request, CancellationToken cancellationToken)
    {
        stock.Pieces[request.Product] -= request.Pieces;
        await publisher.Publish(new Sold(request.Product, request.Pieces), cancellationToken);
        return stock.Pieces[request.Product];
    }
}

internal sealed class RestockHandler(Stock stock) : IRequestHandler<RestockCommand>
{
    public Task Handle(RestockCommand request, CancellationToken cancellationToken)
    {
        stock.Pieces[request.Product] += request.Pieces;
        return Task.CompletedTask;
    }
}

internal sealed class StockHandler(Stock stock) : IRequestHandler<StockQuery, int>
{
    public Task<int> Handle(StockQuery request, CancellationToken cancellationToken) => Task.FromResult(stock.Pieces[request.Product]);
}

internal sealed class ProductNamesHandler(Stock stock) : IStreamRequestHandler<ProductNames, string>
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
    public Task Handle(Sold notification, CancellationToken cancellationToken)
    {
        Console.WriteLine($"Receipt: {notification.Pieces} x {notification.Product}");
        return Task.CompletedTask;
    }
}

internal sealed class TraceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        Console.WriteLine($"-> {typeof(TRequest).Name}");
        return await next();
    }
}

internal sealed class Stock
{
    public Dictionary<string, int> Pieces { get; } = new() { ["Keyboard"] = 10, ["Mouse"] = 3 };
}
