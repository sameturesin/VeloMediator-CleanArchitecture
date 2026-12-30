using Shop.SharedKernel;
using VeloMediator;

namespace Shop.Application.Operations;

/// <summary>Messages of the outbox that failed too often. They wait for a person.</summary>
[RequirePermission(Permissions.Operate)]
public sealed partial record GetUndeliveredMessages : IShopQuery<IReadOnlyList<UndeliveredMessage>>;

internal sealed class GetUndeliveredMessagesHandler(IOutboxAdministration outbox) : IRequestHandler<GetUndeliveredMessages, Result<IReadOnlyList<UndeliveredMessage>>>
{
    public async ValueTask<Result<IReadOnlyList<UndeliveredMessage>>> Handle(GetUndeliveredMessages request, CancellationToken cancellationToken)
        => new List<UndeliveredMessage>(await outbox.List(cancellationToken));
}

[RequirePermission(Permissions.Operate)]
public sealed partial record RetryMessage(Guid Id) : IShopCommand<Unit>;

internal sealed class RetryMessageHandler(IOutboxAdministration outbox) : IRequestHandler<RetryMessage, Result<Unit>>
{
    public async ValueTask<Result<Unit>> Handle(RetryMessage request, CancellationToken cancellationToken)
        => await outbox.Retry(request.Id, cancellationToken)
            ? Unit.Value
            : new Failure(FailureKind.NotFound, "message.unknown", "There is no such message, or it was not given up.");
}

/// <summary>After a long failure of a partner, when many messages wait.</summary>
[RequirePermission(Permissions.Operate)]
public sealed partial record RetryAllMessages : IShopCommand<int>;

internal sealed class RetryAllMessagesHandler(IOutboxAdministration outbox) : IRequestHandler<RetryAllMessages, Result<int>>
{
    public async ValueTask<Result<int>> Handle(RetryAllMessages request, CancellationToken cancellationToken) => await outbox.RetryAll(cancellationToken);
}
