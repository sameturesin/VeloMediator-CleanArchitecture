using Microsoft.EntityFrameworkCore;
using VeloMediator;

namespace Shop.Application.Operations;

/// <summary>
/// SequentialContinueOnError: a preparation that fails does not keep the others from running. The publisher gets all errors together and
/// decides what they mean.
/// </summary>
[NotificationStrategy(PublishStrategy.SequentialContinueOnError)]
public sealed record ShopStarted : INotification;

internal sealed class OpenDatabaseConnection(IShopDb db) : INotificationHandler<ShopStarted>
{
    /// <summary>The first query builds the EF Core model, which would otherwise slow down the first customer.</summary>
    public async ValueTask Handle(ShopStarted notification, CancellationToken cancellationToken) => await db.Products.AnyAsync(cancellationToken);
}

internal sealed class GreetTeam(ITeamChat chat) : INotificationHandler<ShopStarted>
{
    public ValueTask Handle(ShopStarted notification, CancellationToken cancellationToken) => chat.Post("The shop is open.", cancellationToken);
}
