using System.Text.Json.Serialization;
using VeloMediator;

namespace Shop.SharedKernel;

/// <summary>
/// The value of a request, or the reason why there is none. This type belongs to the application, not to the mediator.
/// The two interfaces let behaviors create a failure and see one, without knowing <typeparamref name="T"/>.
/// </summary>
public sealed class Result<T> : IFailureResult<Result<T>>, IHasFailure
{
    // JSON needs it: the cache and the idempotency table store responses and read them again.
    [JsonConstructor]
    private Result(T? value, Failure? failure) => (Value, Failure) = (value, failure);

    public T? Value { get; }

    public Failure? Failure { get; }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    static Result<T> IFailureResult<Result<T>>.FromFailure(Failure failure) => new(default, failure);
}

/// <summary>Commands and queries of this application always return a <see cref="Result{T}"/>. One place says so.</summary>
public interface IShopCommand<T> : ICommand<Result<T>>;

public interface IShopQuery<T> : IQuery<Result<T>>;
