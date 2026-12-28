using Microsoft.EntityFrameworkCore;
using Shop.Application.Operations;
using Shop.Domain;
using Shop.Infrastructure.Persistence;
using Shop.Mailing;
using VeloMediator;

namespace Shop.Api.Setup;

internal static partial class Start
{
    /// <summary>For the sample only. A real application applies its migrations during the deployment, not in every server.</summary>
    public static async Task PrepareDemoDatabase(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var shop = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        await shop.Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<MailingDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<AuditDbContext>().Database.MigrateAsync();
        if (!await shop.Products.AnyAsync())
        {
            shop.Products.AddRange(new Product("Keyboard", 40m, 25), new Product("Mouse", 15m, 100), new Product("Monitor", 180m, 3));
            await shop.SaveChangesAsync();
        }
    }

    public static async Task AnnounceStart(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<IPublisher>().Publish(new ShopStarted());
        }
        catch (AggregateException e)
        {
            LogPreparationFailed(app.Logger, e); // a cold start is better than no start
        }
    }

    [LoggerMessage(1, LogLevel.Warning, "Some preparations failed. The application starts anyway.")]
    private static partial void LogPreparationFailed(ILogger logger, Exception exception);
}
