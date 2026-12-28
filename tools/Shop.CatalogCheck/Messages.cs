using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using Shop.Domain;
using VeloMediator;

namespace Shop.CatalogCheck;

[MediatorModule]
public sealed partial class CatalogCheckModule;

/// <summary>Reads the file line by line, so its size does not matter.</summary>
public sealed record ReadLines(string Path) : IStreamQuery<Line>;

public readonly record struct Line(int Number, string Text);

internal sealed class ReadLinesHandler : IStreamQueryHandler<ReadLines, Line>
{
    public async IAsyncEnumerable<Line> Handle(ReadLines query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var number = 0;
        await foreach (var text in File.ReadLinesAsync(query.Path, cancellationToken))
        {
            yield return new Line(++number, text);
        }
    }
}

/// <summary>Sent once for each line. The handler and all behaviors are singletons, so sending it allocates nothing.</summary>
public readonly record struct CheckLine(string Text) : IRequest<LineProblem>;

public enum LineProblem
{
    None,
    WrongShape,
    Name,
    Price,
    Stock,
}

[HandlerLifetime(Lifetime.Singleton)]
internal sealed class CheckLineHandler : IRequestHandler<CheckLine, LineProblem>
{
    public ValueTask<LineProblem> Handle(CheckLine request, CancellationToken cancellationToken)
    {
        var text = request.Text.AsSpan();
        Span<Range> parts = stackalloc Range[4];
        return new(text.Split(parts, ';') != 3 ? LineProblem.WrongShape
            : text[parts[0]].Trim() is { Length: 0 or > Product.MaxNameLength } ? LineProblem.Name
            : !decimal.TryParse(text[parts[1]], NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price <= 0 ? LineProblem.Price
            : !int.TryParse(text[parts[2]], NumberStyles.None, CultureInfo.InvariantCulture, out _) ? LineProblem.Stock
            : LineProblem.None);
    }
}

/// <summary>A short text that changes with the content. It shows later which file was checked.</summary>
public sealed record Fingerprint(string Path) : IQuery<string>;

/// <summary>Transient: the handler keeps state while it works, so no two requests may share it, not even in one scope.</summary>
[HandlerLifetime(Lifetime.Transient)]
internal sealed class FingerprintHandler : IRequestHandler<Fingerprint, string>
{
    private readonly StringBuilder _text = new();

    public async ValueTask<string> Handle(Fingerprint request, CancellationToken cancellationToken)
    {
        await using var file = File.OpenRead(request.Path);
        foreach (var part in await SHA256.HashDataAsync(file, cancellationToken))
        {
            _text.Append(part.ToString("x2", CultureInfo.InvariantCulture));
        }

        return _text.ToString(0, 12);
    }
}

/// <summary>Counts all requests. One instance for the whole program.</summary>
internal sealed class RequestCounter
{
    private int _count;

    public int Count => _count;

    public void Add() => Interlocked.Increment(ref _count);
}

internal sealed class CountRequests<TRequest, TResponse>(RequestCounter counter) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public ValueTask<TResponse> Handle(TRequest request, RequestPipeline<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        counter.Add();
        return next.Invoke(request, cancellationToken);
    }
}

/// <summary>A file that cannot be read is no bug of the program. The caller gets a failure with a clear text.</summary>
internal sealed class FileErrors<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IQuery<TResponse>
{
    public async ValueTask<TResponse> Handle(TRequest request, RequestPipeline<TRequest, TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next.Invoke(request, cancellationToken);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return next.Fail(new Failure(e is FileNotFoundException ? FailureKind.NotFound : FailureKind.Unexpected, "file.unreadable", e.Message));
        }
    }
}
